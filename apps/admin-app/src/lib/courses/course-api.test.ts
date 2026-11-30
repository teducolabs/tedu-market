import * as apiClient from '@tedu-market/api-client';
import { listUsers } from '../instructors/instructor-api';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import {
  createCourse,
  getCourse,
  listInstructorOptions,
  listManagedCourses,
  toSortName,
  updateCourse,
  uploadThumbnail,
  validateThumbnailFile,
} from './course-api';

vi.mock('@tedu-market/api-client', () => ({
  getApiV1ManagedCourses: vi.fn(),
  getApiV1CoursesByCourseId: vi.fn(),
  postApiV1Courses: vi.fn(),
  putApiV1CoursesByCourseId: vi.fn(),
  postApiV1CoursesByCourseIdThumbnailUpload: vi.fn(),
  putApiV1CoursesByCourseIdThumbnail: vi.fn(),
}));

vi.mock('../instructors/instructor-api', () => ({ USERS_MAX_PAGE_SIZE: 100, listUsers: vi.fn() }));

const ok = { ok: true, status: 200 };
const asResult = (value: unknown) => value as never;
const courseDto = {
  courseId: 'c1',
  instructorProfileId: 'p1',
  categoryId: 'cat1',
  title: 'C# cơ bản',
  slug: 'c-co-ban',
  description: null,
  price: '499000',
  status: 'Draft',
  thumbnailUrl: null,
  rejectionReason: null,
};
const input = { categoryId: 'cat1', title: 'C# cơ bản', description: '', price: 499000 };
const image = (type: string, size: number) => new File([new Uint8Array(size)], 'a.png', { type });

describe('course-api', () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('lists managed courses with 20 rows per page and converts numbers', async () => {
    // Arrange
    vi.mocked(apiClient.getApiV1ManagedCourses).mockResolvedValue(
      asResult({
        response: ok,
        data: {
          items: [{ courseId: 'c1', price: '1200000', status: 'Published' }],
          pageNumber: '2',
          pageSize: 20,
          totalCount: '21',
        },
      }),
    );

    // Act
    const result = await listManagedCourses({
      pageNumber: 2,
      status: null,
      searchText: '',
      sort: null,
    });

    // Assert
    expect(apiClient.getApiV1ManagedCourses).toHaveBeenCalledWith({
      query: { pageNumber: 2, pageSize: 20, sort: 'newest' },
    });
    expect(result).toMatchObject({
      isSuccess: true,
      value: { pageNumber: 2, pageSize: 20, totalCount: 21 },
    });
    expect(result.isSuccess && result.value.items[0]?.price).toBe(1200000);
  });

  it('returns failure when listing responds with an error', async () => {
    // Arrange
    vi.mocked(apiClient.getApiV1ManagedCourses).mockResolvedValue(
      asResult({ response: { ok: false, status: 500 } }),
    );

    // Act / Assert
    expect(
      await listManagedCourses({ pageNumber: 1, status: null, searchText: '', sort: null }),
    ).toEqual({ isSuccess: false });
  });

  it('loads a course for the form with empty description instead of null', async () => {
    // Arrange
    vi.mocked(apiClient.getApiV1CoursesByCourseId).mockResolvedValue(
      asResult({ response: ok, data: courseDto }),
    );

    // Act
    const result = await getCourse('c1');

    // Assert
    expect(result).toMatchObject({ isSuccess: true, value: { description: '', price: 499000 } });
  });

  it('returns failure when the course cannot be loaded', async () => {
    // Arrange
    vi.mocked(apiClient.getApiV1CoursesByCourseId).mockResolvedValue(
      asResult({ response: { ok: false, status: 403 } }),
    );

    // Act / Assert
    expect(await getCourse('c1')).toEqual({ isSuccess: false });
  });

  it('creates a course and passes the chosen Instructor profile', async () => {
    // Arrange
    vi.mocked(apiClient.postApiV1Courses).mockResolvedValue(
      asResult({ response: { ok: true, status: 201 }, data: courseDto }),
    );

    // Act
    const result = await createCourse(input, 'p1');

    // Assert
    expect(apiClient.postApiV1Courses).toHaveBeenCalledWith({
      body: { ...input, instructorProfileId: 'p1' },
    });
    expect(result).toMatchObject({ isSuccess: true, course: { courseId: 'c1' } });
  });

  it('maps 400 field errors to the matching fields', async () => {
    // Arrange
    vi.mocked(apiClient.postApiV1Courses).mockResolvedValue(
      asResult({
        response: { ok: false, status: 400 },
        error: { errors: { title: ['Tiêu đề quá dài'], price: ['Giá không hợp lệ'] } },
      }),
    );

    // Act
    const result = await createCourse(input, null);

    // Assert
    expect(result).toEqual({
      isSuccess: false,
      fieldErrors: { title: 'Tiêu đề quá dài', price: 'Giá không hợp lệ' },
      message: null,
    });
  });

  it('returns a generic message for errors without field details', async () => {
    // Arrange
    vi.mocked(apiClient.putApiV1CoursesByCourseId).mockResolvedValue(
      asResult({ response: { ok: false, status: 500 } }),
    );

    // Act
    const result = await updateCourse('c1', input);

    // Assert
    expect(result).toMatchObject({ isSuccess: false, fieldErrors: {} });
    expect(result.isSuccess ? null : result.message).toContain('Có sự cố khi lưu Khóa học');
  });

  it('updates a course by id', async () => {
    // Arrange
    vi.mocked(apiClient.putApiV1CoursesByCourseId).mockResolvedValue(
      asResult({ response: ok, data: courseDto }),
    );

    // Act
    const result = await updateCourse('c1', input);

    // Assert
    expect(apiClient.putApiV1CoursesByCourseId).toHaveBeenCalledWith({
      path: { courseId: 'c1' },
      body: input,
    });
    expect(result.isSuccess).toBe(true);
  });

  it.each([
    ['image/png', 1024, null],
    ['image/jpeg', 2 * 1024 * 1024, null],
    ['image/webp', 1, null],
    ['image/gif', 1024, 'Chỉ nhận ảnh JPEG, PNG hoặc WebP, tối đa 2 MB.'],
    ['image/png', 2 * 1024 * 1024 + 1, 'Chỉ nhận ảnh JPEG, PNG hoặc WebP, tối đa 2 MB.'],
    ['image/png', 0, 'Chỉ nhận ảnh JPEG, PNG hoặc WebP, tối đa 2 MB.'],
  ])('validates thumbnail %s of %i bytes', (type, size, expected) => {
    // Act / Assert
    expect(validateThumbnailFile({ type, size })).toBe(expected);
  });

  it('uploads the thumbnail directly with the signed URL and attaches the object key', async () => {
    // Arrange
    const fetchMock = vi.fn().mockResolvedValue({ ok: true });
    vi.stubGlobal('fetch', fetchMock);
    vi.mocked(apiClient.postApiV1CoursesByCourseIdThumbnailUpload).mockResolvedValue(
      asResult({
        response: ok,
        data: {
          uploadUrl: 'https://minio.test/put',
          objectKey: 'c1/a.png',
          contentType: 'image/png',
        },
      }),
    );
    vi.mocked(apiClient.putApiV1CoursesByCourseIdThumbnail).mockResolvedValue(
      asResult({ response: ok, data: { ...courseDto, thumbnailUrl: 'https://x/c1/a.png' } }),
    );
    const file = image('image/png', 10);

    // Act
    const result = await uploadThumbnail('c1', file);

    // Assert
    expect(apiClient.postApiV1CoursesByCourseIdThumbnailUpload).toHaveBeenCalledWith({
      path: { courseId: 'c1' },
      body: { contentType: 'image/png', contentLength: 10 },
    });
    expect(fetchMock).toHaveBeenCalledWith('https://minio.test/put', {
      method: 'PUT',
      headers: { 'Content-Type': 'image/png' },
      body: file,
    });
    expect(apiClient.putApiV1CoursesByCourseIdThumbnail).toHaveBeenCalledWith({
      path: { courseId: 'c1' },
      body: { objectKey: 'c1/a.png' },
    });
    expect(result).toMatchObject({
      isSuccess: true,
      course: { thumbnailUrl: 'https://x/c1/a.png' },
    });
  });

  it('rejects a wrong file before calling the api', async () => {
    // Act
    const result = await uploadThumbnail('c1', image('image/gif', 10));

    // Assert
    expect(result).toMatchObject({ isSuccess: false });
    expect(apiClient.postApiV1CoursesByCourseIdThumbnailUpload).not.toHaveBeenCalled();
  });

  it('fails without attaching when the storage rejects the upload', async () => {
    // Arrange
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue({ ok: false }));
    vi.mocked(apiClient.postApiV1CoursesByCourseIdThumbnailUpload).mockResolvedValue(
      asResult({
        response: ok,
        data: { uploadUrl: 'u', objectKey: 'k', contentType: 'image/png' },
      }),
    );

    // Act
    const result = await uploadThumbnail('c1', image('image/png', 10));

    // Assert
    expect(result).toMatchObject({ isSuccess: false });
    expect(apiClient.putApiV1CoursesByCourseIdThumbnail).not.toHaveBeenCalled();
  });

  it('fails when the network drops during the upload', async () => {
    // Arrange
    vi.stubGlobal('fetch', vi.fn().mockRejectedValue(new TypeError('network')));
    vi.mocked(apiClient.postApiV1CoursesByCourseIdThumbnailUpload).mockResolvedValue(
      asResult({
        response: ok,
        data: { uploadUrl: 'u', objectKey: 'k', contentType: 'image/png' },
      }),
    );

    // Act
    const result = await uploadThumbnail('c1', image('image/png', 10));

    // Assert
    expect(result).toMatchObject({ isSuccess: false });
  });

  it('fails when the upload ticket cannot be issued', async () => {
    // Arrange
    vi.mocked(apiClient.postApiV1CoursesByCourseIdThumbnailUpload).mockResolvedValue(
      asResult({ response: { ok: false, status: 403 } }),
    );

    // Act
    const result = await uploadThumbnail('c1', image('image/png', 10));

    // Assert
    expect(result).toMatchObject({ isSuccess: false });
  });

  it('fails when attaching the uploaded key is refused', async () => {
    // Arrange
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue({ ok: true }));
    vi.mocked(apiClient.postApiV1CoursesByCourseIdThumbnailUpload).mockResolvedValue(
      asResult({
        response: ok,
        data: { uploadUrl: 'u', objectKey: 'k', contentType: 'image/png' },
      }),
    );
    vi.mocked(apiClient.putApiV1CoursesByCourseIdThumbnail).mockResolvedValue(
      asResult({ response: { ok: false, status: 400 } }),
    );

    // Act
    const result = await uploadThumbnail('c1', image('image/png', 10));

    // Assert
    expect(result).toMatchObject({ isSuccess: false });
  });

  it('reads every page of Instructors and labels them by display name, falling back to email', async () => {
    // Arrange
    const user = (id: string, displayName: string | null, email: string) => ({
      userId: id,
      email,
      roles: ['Instructor'],
      instructorProfileId: `p-${id}`,
      displayName,
    });
    vi.mocked(listUsers)
      .mockResolvedValueOnce({
        isSuccess: true,
        value: {
          items: [user('1', 'Cô Lan', 'a@x.vn')],
          pageNumber: 1,
          pageSize: 1,
          totalCount: 2,
        },
      })
      .mockResolvedValueOnce({
        isSuccess: true,
        value: { items: [user('2', null, 'b@x.vn')], pageNumber: 2, pageSize: 1, totalCount: 2 },
      });

    // Act
    const result = await listInstructorOptions();

    // Assert
    expect(listUsers).toHaveBeenNthCalledWith(1, 'Instructor', 1, 100);
    expect(listUsers).toHaveBeenNthCalledWith(2, 'Instructor', 2, 100);
    expect(result).toEqual({
      isSuccess: true,
      value: [
        { instructorProfileId: 'p-1', label: 'Cô Lan' },
        { instructorProfileId: 'p-2', label: 'b@x.vn' },
      ],
    });
  });

  it('fails when a page of Instructors cannot be read', async () => {
    // Arrange
    vi.mocked(listUsers).mockResolvedValue({ isSuccess: false });

    // Act / Assert
    expect(await listInstructorOptions()).toEqual({ isSuccess: false });
  });

  it('sends the status filter, trimmed search text and column sort', async () => {
    // Arrange
    vi.mocked(apiClient.getApiV1ManagedCourses).mockResolvedValue(
      asResult({ response: ok, data: { items: [], pageNumber: 1, pageSize: 20, totalCount: 0 } }),
    );

    // Act
    await listManagedCourses({
      pageNumber: 1,
      status: 'Rejected',
      searchText: '  lap trinh ',
      sort: { column: 'price', direction: 'desc' },
    });

    // Assert
    expect(apiClient.getApiV1ManagedCourses).toHaveBeenCalledWith({
      query: { pageNumber: 1, pageSize: 20, sort: 'priceDesc', status: 'Rejected', q: 'lap trinh' },
    });
  });

  it.each([
    [null, 'newest'],
    [{ column: 'title', direction: 'asc' }, 'titleAsc'],
    [{ column: 'title', direction: 'desc' }, 'titleDesc'],
    [{ column: 'status', direction: 'asc' }, 'statusAsc'],
    [{ column: 'updatedAt', direction: 'desc' }, 'updatedDesc'],
  ] as const)('maps sort %j to %s', (sort, expected) => {
    // Act / Assert
    expect(toSortName(sort as never)).toBe(expected);
  });
});
