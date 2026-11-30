import * as apiClient from '@tedu-market/api-client';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import {
  approveCourse,
  listCourseRejections,
  rejectCourse,
  resubmitCourse,
  submitCourse,
} from './course-approval-api';

vi.mock('@tedu-market/api-client', () => ({
  getApiV1CoursesByCourseIdRejections: vi.fn(),
  postApiV1CoursesByCourseIdSubmission: vi.fn(),
  postApiV1CoursesByCourseIdResubmission: vi.fn(),
  postApiV1CoursesByCourseIdApproval: vi.fn(),
  postApiV1CoursesByCourseIdRejection: vi.fn(),
}));

const ok = { ok: true, status: 200 };
const badRequest = { ok: false, status: 400 };
const asResult = (value: unknown) => value as never;
const courseDto = {
  courseId: 'c1',
  instructorProfileId: 'p1',
  categoryId: 'cat1',
  title: 'C# cơ bản',
  slug: 'c-co-ban',
  description: null,
  price: '499000',
  status: 'PendingApproval',
  thumbnailUrl: null,
  rejectionReason: null,
};

describe('course-approval-api', () => {
  beforeEach(() => {
    vi.resetAllMocks();
  });

  it.each([
    ['submitCourse', submitCourse, 'postApiV1CoursesByCourseIdSubmission'],
    ['resubmitCourse', resubmitCourse, 'postApiV1CoursesByCourseIdResubmission'],
    ['approveCourse', approveCourse, 'postApiV1CoursesByCourseIdApproval'],
  ] as const)(
    '%s posts to the course and returns the course with its new status',
    async (_, run, endpoint) => {
      // Arrange
      vi.mocked(apiClient[endpoint]).mockResolvedValue(asResult({ response: ok, data: courseDto }));

      // Act
      const result = await run('c1');

      // Assert
      expect(apiClient[endpoint]).toHaveBeenCalledWith({ path: { courseId: 'c1' } });
      expect(result).toMatchObject({
        isSuccess: true,
        course: { courseId: 'c1', status: 'PendingApproval', price: 499000 },
      });
    },
  );

  it('maps COURSE_HAS_NO_LESSON to NoLesson', async () => {
    // Arrange
    vi.mocked(apiClient.postApiV1CoursesByCourseIdSubmission).mockResolvedValue(
      asResult({ response: badRequest, error: { errorCode: 'COURSE_HAS_NO_LESSON' } }),
    );

    // Act
    const result = await submitCourse('c1');

    // Assert
    expect(result).toEqual({ isSuccess: false, failure: 'NoLesson' });
  });

  it('maps INVALID_COURSE_STATUS to InvalidStatus (already handled by another Admin)', async () => {
    // Arrange
    vi.mocked(apiClient.postApiV1CoursesByCourseIdApproval).mockResolvedValue(
      asResult({ response: badRequest, error: { errorCode: 'INVALID_COURSE_STATUS' } }),
    );

    // Act
    const result = await approveCourse('c1');

    // Assert
    expect(result).toEqual({ isSuccess: false, failure: 'InvalidStatus' });
  });

  it('maps any other failure to Other', async () => {
    // Arrange
    vi.mocked(apiClient.postApiV1CoursesByCourseIdResubmission).mockResolvedValue(
      asResult({ response: { ok: false, status: 500 }, error: { errorCode: 'X' } }),
    );

    // Act
    const result = await resubmitCourse('c1');

    // Assert
    expect(result).toEqual({ isSuccess: false, failure: 'Other' });
  });

  it('rejects with the reason in the body', async () => {
    // Arrange
    vi.mocked(apiClient.postApiV1CoursesByCourseIdRejection).mockResolvedValue(
      asResult({
        response: ok,
        data: { ...courseDto, status: 'Rejected', rejectionReason: 'Thiếu' },
      }),
    );

    // Act
    const result = await rejectCourse('c1', 'Thiếu');

    // Assert
    expect(apiClient.postApiV1CoursesByCourseIdRejection).toHaveBeenCalledWith({
      path: { courseId: 'c1' },
      body: { rejectionReason: 'Thiếu' },
    });
    expect(result).toMatchObject({
      isSuccess: true,
      course: { status: 'Rejected', rejectionReason: 'Thiếu' },
    });
  });

  it('returns the field error of rejectionReason on a 400', async () => {
    // Arrange
    vi.mocked(apiClient.postApiV1CoursesByCourseIdRejection).mockResolvedValue(
      asResult({
        response: badRequest,
        error: { errors: { rejectionReason: ['Lý do từ chối là bắt buộc'] } },
      }),
    );

    // Act
    const result = await rejectCourse('c1', ' ');

    // Assert
    expect(result).toEqual({
      isSuccess: false,
      failure: 'Other',
      rejectionReasonError: 'Lý do từ chối là bắt buộc',
    });
  });

  it('lists the rejections of a course, newest first as the server returns them', async () => {
    // Arrange
    vi.mocked(apiClient.getApiV1CoursesByCourseIdRejections).mockResolvedValue(
      asResult({
        response: ok,
        data: [
          {
            courseRejectionId: 'r2',
            courseId: 'c1',
            rejectionReason: 'Thiếu video',
            rejectedByUserId: 'u1',
            rejectedAt: '2026-11-30T10:00:00Z',
          },
          {
            courseRejectionId: 'r1',
            courseId: 'c1',
            rejectionReason: 'Thiếu mô tả',
            rejectedByUserId: 'u1',
            rejectedAt: '2026-11-29T10:00:00Z',
          },
        ],
      }),
    );

    // Act
    const result = await listCourseRejections('c1');

    // Assert
    expect(apiClient.getApiV1CoursesByCourseIdRejections).toHaveBeenCalledWith({
      path: { courseId: 'c1' },
    });
    expect(result).toEqual({
      isSuccess: true,
      value: [
        {
          courseRejectionId: 'r2',
          rejectionReason: 'Thiếu video',
          rejectedAt: '2026-11-30T10:00:00Z',
        },
        {
          courseRejectionId: 'r1',
          rejectionReason: 'Thiếu mô tả',
          rejectedAt: '2026-11-29T10:00:00Z',
        },
      ],
    });
  });

  it('reports a failure when the rejections cannot be loaded', async () => {
    // Arrange
    vi.mocked(apiClient.getApiV1CoursesByCourseIdRejections).mockResolvedValue(
      asResult({ response: { ok: false, status: 500 } }),
    );

    // Act
    const result = await listCourseRejections('c1');

    // Assert
    expect(result).toEqual({ isSuccess: false });
  });
});
