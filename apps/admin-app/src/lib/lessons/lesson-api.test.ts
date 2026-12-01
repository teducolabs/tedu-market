import * as apiClient from '@tedu-market/api-client';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import {
  createLesson,
  deleteLesson,
  listLessons,
  moveLesson,
  reorderLessons,
  setLessonPreview,
  updateLesson,
} from './lesson-api';

vi.mock('@tedu-market/api-client', () => ({
  getApiV1CoursesByCourseIdLessons: vi.fn(),
  postApiV1CoursesByCourseIdLessons: vi.fn(),
  putApiV1CoursesByCourseIdLessonsByLessonId: vi.fn(),
  deleteApiV1CoursesByCourseIdLessonsByLessonId: vi.fn(),
  putApiV1CoursesByCourseIdLessonsOrder: vi.fn(),
  putApiV1CoursesByCourseIdLessonsByLessonIdPreview: vi.fn(),
}));

const ok = { ok: true, status: 200 };
const asResult = (value: unknown) => value as never;
const dto = (
  id: string,
  order: number | string,
  isPreview = false,
  videoProcessingStatus?: string | null,
) => ({
  lessonId: id,
  courseId: 'c1',
  lessonTitle: `Bài ${id}`,
  lessonOrder: order,
  isPreview,
  ...(videoProcessingStatus === undefined ? {} : { videoProcessingStatus }),
});

describe('lesson-api', () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it('lists lessons sorted by LessonOrder with numeric order', async () => {
    // Arrange
    vi.mocked(apiClient.getApiV1CoursesByCourseIdLessons).mockResolvedValue(
      asResult({ response: ok, data: [dto('b', '2', false, null), dto('a', 1, true, 'Ready')] }),
    );

    // Act
    const result = await listLessons('c1');

    // Assert
    expect(result).toEqual({
      isSuccess: true,
      value: [
        {
          lessonId: 'a',
          courseId: 'c1',
          lessonTitle: 'Bài a',
          lessonOrder: 1,
          isPreview: true,
          videoProcessingStatus: 'Ready',
        },
        {
          lessonId: 'b',
          courseId: 'c1',
          lessonTitle: 'Bài b',
          lessonOrder: 2,
          isPreview: false,
          videoProcessingStatus: null,
        },
      ],
    });
    expect(apiClient.getApiV1CoursesByCourseIdLessons).toHaveBeenCalledWith({
      path: { courseId: 'c1' },
    });
  });

  it('returns failure when listing responds with an error', async () => {
    // Arrange
    vi.mocked(apiClient.getApiV1CoursesByCourseIdLessons).mockResolvedValue(
      asResult({ response: { ok: false, status: 500 } }),
    );

    // Act
    const result = await listLessons('c1');

    // Assert
    expect(result).toEqual({ isSuccess: false });
  });

  it('sends the title and returns the lesson when creating', async () => {
    // Arrange
    vi.mocked(apiClient.postApiV1CoursesByCourseIdLessons).mockResolvedValue(
      asResult({ response: { ok: true, status: 201 }, data: dto('a', 1) }),
    );

    // Act
    const result = await createLesson('c1', 'Bài a');

    // Assert
    expect(result).toMatchObject({ isSuccess: true, lesson: { lessonId: 'a', lessonOrder: 1 } });
    expect(apiClient.postApiV1CoursesByCourseIdLessons).toHaveBeenCalledWith({
      path: { courseId: 'c1' },
      body: { lessonTitle: 'Bài a' },
    });
  });

  it('maps the 400 lessonTitle error to the field when creating', async () => {
    // Arrange
    vi.mocked(apiClient.postApiV1CoursesByCourseIdLessons).mockResolvedValue(
      asResult({
        response: { ok: false, status: 400 },
        error: { errors: { lessonTitle: ['Tiêu đề bài học bắt buộc'] } },
      }),
    );

    // Act
    const result = await createLesson('c1', '');

    // Assert
    expect(result).toEqual({
      isSuccess: false,
      lessonTitleError: 'Tiêu đề bài học bắt buộc',
      message: null,
    });
  });

  it('returns a generic message for a non-field failure when updating', async () => {
    // Arrange
    vi.mocked(apiClient.putApiV1CoursesByCourseIdLessonsByLessonId).mockResolvedValue(
      asResult({ response: { ok: false, status: 500 } }),
    );

    // Act
    const result = await updateLesson('c1', 'a', 'Mới');

    // Assert
    expect(result).toEqual({
      isSuccess: false,
      lessonTitleError: undefined,
      message: 'Có sự cố khi lưu Bài học. Bạn thử lại sau ít phút.',
    });
    expect(apiClient.putApiV1CoursesByCourseIdLessonsByLessonId).toHaveBeenCalledWith({
      path: { courseId: 'c1', lessonId: 'a' },
      body: { lessonTitle: 'Mới' },
    });
  });

  it('reports success and failure when deleting', async () => {
    // Arrange
    vi.mocked(apiClient.deleteApiV1CoursesByCourseIdLessonsByLessonId)
      .mockResolvedValueOnce(asResult({ response: ok }))
      .mockResolvedValueOnce(asResult({ response: { ok: false, status: 404 } }));

    // Act
    const first = await deleteLesson('c1', 'a');
    const second = await deleteLesson('c1', 'a');

    // Assert
    expect(first).toEqual({ isSuccess: true });
    expect(second).toEqual({ isSuccess: false });
  });

  it('sends every lesson id in the new order and returns the stored list', async () => {
    // Arrange
    vi.mocked(apiClient.putApiV1CoursesByCourseIdLessonsOrder).mockResolvedValue(
      asResult({ response: ok, data: [dto('b', 1), dto('a', 2)] }),
    );

    // Act
    const result = await reorderLessons('c1', ['b', 'a']);

    // Assert
    expect(result).toMatchObject({
      isSuccess: true,
      value: [{ lessonId: 'b' }, { lessonId: 'a' }],
    });
    expect(apiClient.putApiV1CoursesByCourseIdLessonsOrder).toHaveBeenCalledWith({
      path: { courseId: 'c1' },
      body: { lessonIds: ['b', 'a'] },
    });
  });

  it('returns failure when reordering responds with an error', async () => {
    // Arrange
    vi.mocked(apiClient.putApiV1CoursesByCourseIdLessonsOrder).mockResolvedValue(
      asResult({ response: { ok: false, status: 400 } }),
    );

    // Act
    const result = await reorderLessons('c1', ['a']);

    // Assert
    expect(result).toEqual({ isSuccess: false });
  });

  it('sends the preview flag and returns the lesson', async () => {
    // Arrange
    vi.mocked(apiClient.putApiV1CoursesByCourseIdLessonsByLessonIdPreview).mockResolvedValue(
      asResult({ response: ok, data: dto('a', 1, true) }),
    );

    // Act
    const result = await setLessonPreview('c1', 'a', true);

    // Assert
    expect(result).toMatchObject({ isSuccess: true, value: { isPreview: true } });
    expect(apiClient.putApiV1CoursesByCourseIdLessonsByLessonIdPreview).toHaveBeenCalledWith({
      path: { courseId: 'c1', lessonId: 'a' },
      body: { isPreview: true },
    });
  });

  it('returns failure when setting preview responds with an error', async () => {
    // Arrange
    vi.mocked(apiClient.putApiV1CoursesByCourseIdLessonsByLessonIdPreview).mockResolvedValue(
      asResult({ response: { ok: false, status: 403 } }),
    );

    // Act
    const result = await setLessonPreview('c1', 'a', false);

    // Assert
    expect(result).toEqual({ isSuccess: false });
  });
});

describe('moveLesson', () => {
  it('moves an item to the target index', () => {
    expect(moveLesson(['a', 'b', 'c'], 0, 2)).toEqual(['b', 'c', 'a']);
    expect(moveLesson(['a', 'b', 'c'], 2, 0)).toEqual(['c', 'a', 'b']);
  });

  it('returns null when nothing changes or an index is out of range', () => {
    expect(moveLesson(['a', 'b'], 1, 1)).toBeNull();
    expect(moveLesson(['a', 'b'], -1, 0)).toBeNull();
    expect(moveLesson(['a', 'b'], 0, 2)).toBeNull();
  });
});
