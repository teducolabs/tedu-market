import {
  getApiV1CoursesByCourseIdRejections,
  postApiV1CoursesByCourseIdApproval,
  postApiV1CoursesByCourseIdRejection,
  postApiV1CoursesByCourseIdResubmission,
  postApiV1CoursesByCourseIdSubmission,
  type CourseDto,
} from '@tedu-market/api-client';
import { toCourseItem, type CourseItem } from './course-api';

export const REJECTION_REASON_MAX_LENGTH = 1000;

/** `InvalidStatus`: khóa không còn ở trạng thái nguồn (Admin khác đã xử lý, hoặc đã Gửi duyệt); `NoLesson`: chưa có Bài học. */
export type TransitionFailure = 'InvalidStatus' | 'NoLesson' | 'Other';

export type TransitionResult =
  { isSuccess: true; course: CourseItem } | { isSuccess: false; failure: TransitionFailure };

export type RejectCourseResult =
  | { isSuccess: true; course: CourseItem }
  | { isSuccess: false; failure: TransitionFailure; rejectionReasonError: string | undefined };

function errorCodeOf(error: unknown): string | undefined {
  if (typeof error !== 'object' || error === null) {
    return undefined;
  }
  const code = (error as { errorCode?: unknown }).errorCode;
  return typeof code === 'string' ? code : undefined;
}

function toFailure(response: Response | undefined, error: unknown): TransitionFailure {
  if (response?.status !== 400) {
    return 'Other';
  }
  const code = errorCodeOf(error);
  if (code === 'INVALID_COURSE_STATUS') {
    return 'InvalidStatus';
  }
  return code === 'COURSE_HAS_NO_LESSON' ? 'NoLesson' : 'Other';
}

function toTransitionResult(
  response: Response | undefined,
  data: CourseDto | undefined,
  error: unknown,
): TransitionResult {
  return response?.ok === true && data !== undefined
    ? { isSuccess: true, course: toCourseItem(data) }
    : { isSuccess: false, failure: toFailure(response, error) };
}

function reasonError(response: Response | undefined, error: unknown): string | undefined {
  if (response?.status !== 400 || typeof error !== 'object' || error === null) {
    return undefined;
  }
  const errors = (error as { errors?: unknown }).errors;
  if (typeof errors !== 'object' || errors === null) {
    return undefined;
  }
  const messages = (errors as Record<string, unknown>).rejectionReason;
  return Array.isArray(messages) && typeof messages[0] === 'string' ? messages[0] : undefined;
}

/** Gọi `POST /api/v1/courses/{courseId}/submission` (FR-21): Instructor → Chờ duyệt (khóa học); Admin → Đã đăng ngay. */
export async function submitCourse(courseId: string): Promise<TransitionResult> {
  const { data, response, error } = await postApiV1CoursesByCourseIdSubmission({
    path: { courseId },
  });
  return toTransitionResult(response, data, error);
}

/** Gọi `POST /api/v1/courses/{courseId}/resubmission` (FR-51): khóa Bị từ chối → Chờ duyệt (khóa học). */
export async function resubmitCourse(courseId: string): Promise<TransitionResult> {
  const { data, response, error } = await postApiV1CoursesByCourseIdResubmission({
    path: { courseId },
  });
  return toTransitionResult(response, data, error);
}

/** Gọi `POST /api/v1/courses/{courseId}/approval` (FR-36, chỉ Admin): Chờ duyệt (khóa học) → Đã đăng. */
export async function approveCourse(courseId: string): Promise<TransitionResult> {
  const { data, response, error } = await postApiV1CoursesByCourseIdApproval({
    path: { courseId },
  });
  return toTransitionResult(response, data, error);
}

/** Gọi `POST /api/v1/courses/{courseId}/rejection` (FR-49, chỉ Admin): Chờ duyệt (khóa học) → Bị từ chối kèm Lý do từ chối. */
export async function rejectCourse(
  courseId: string,
  rejectionReason: string,
): Promise<RejectCourseResult> {
  const { data, response, error } = await postApiV1CoursesByCourseIdRejection({
    path: { courseId },
    body: { rejectionReason },
  });
  const result = toTransitionResult(response, data, error);
  return result.isSuccess
    ? result
    : { ...result, rejectionReasonError: reasonError(response, error) };
}

export interface CourseRejectionItem {
  courseRejectionId: string;
  rejectionReason: string;
  rejectedAt: string;
}

/** Gọi `GET /api/v1/courses/{courseId}/rejections` (T103): mọi Lần từ chối của khóa, mới nhất trước. */
export async function listCourseRejections(
  courseId: string,
): Promise<{ isSuccess: true; value: CourseRejectionItem[] } | { isSuccess: false }> {
  const { data, response } = await getApiV1CoursesByCourseIdRejections({ path: { courseId } });
  if (response?.ok !== true || data === undefined) {
    return { isSuccess: false };
  }
  return {
    isSuccess: true,
    value: data.map((item) => ({
      courseRejectionId: item.courseRejectionId,
      rejectionReason: item.rejectionReason,
      rejectedAt: item.rejectedAt,
    })),
  };
}
