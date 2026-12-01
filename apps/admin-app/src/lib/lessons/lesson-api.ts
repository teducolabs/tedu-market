import {
  deleteApiV1CoursesByCourseIdLessonsByLessonId,
  getApiV1CoursesByCourseIdLessons,
  postApiV1CoursesByCourseIdLessons,
  putApiV1CoursesByCourseIdLessonsByLessonId,
  putApiV1CoursesByCourseIdLessonsByLessonIdPreview,
  putApiV1CoursesByCourseIdLessonsOrder,
  type LessonDto,
  type LessonListItemDto,
} from '@tedu-market/api-client';
import { toVideoProcessingStatus, type VideoProcessingStatus } from '../videos/video-status';

export interface LessonItem {
  lessonId: string;
  courseId: string;
  lessonTitle: string;
  lessonOrder: number;
  isPreview: boolean;
  /** Trạng thái xử lý Video; `null` nếu bài chưa có Video hoặc API (thao tác ghi) không trả trạng thái. */
  videoProcessingStatus: VideoProcessingStatus | null;
}

export type LoadResult<T> = { isSuccess: true; value: T } | { isSuccess: false };
export type ActionResult = { isSuccess: boolean };
export type SaveLessonResult =
  | { isSuccess: true; lesson: LessonItem }
  | { isSuccess: false; lessonTitleError: string | undefined; message: string | null };

export const LESSON_TITLE_MAX_LENGTH = 200;

const GENERIC_SAVE_ERROR = 'Có sự cố khi lưu Bài học. Bạn thử lại sau ít phút.';

function toLessonItem(dto: LessonDto | LessonListItemDto): LessonItem {
  const status = 'videoProcessingStatus' in dto ? dto.videoProcessingStatus : null;
  return {
    lessonId: dto.lessonId,
    courseId: dto.courseId,
    lessonTitle: dto.lessonTitle,
    lessonOrder: Number(dto.lessonOrder),
    isPreview: dto.isPreview,
    videoProcessingStatus: typeof status === 'string' ? toVideoProcessingStatus(status) : null,
  };
}

function toLessons(dtos: (LessonDto | LessonListItemDto)[]): LessonItem[] {
  return dtos.map(toLessonItem).sort((a, b) => a.lessonOrder - b.lessonOrder);
}

function titleError(response: Response | undefined, error: unknown): string | undefined {
  if (response?.status !== 400 || typeof error !== 'object' || error === null) {
    return undefined;
  }
  const errors = (error as { errors?: unknown }).errors;
  if (typeof errors !== 'object' || errors === null) {
    return undefined;
  }
  const messages = (errors as Record<string, unknown>).lessonTitle;
  return Array.isArray(messages) && typeof messages[0] === 'string' ? messages[0] : undefined;
}

function toSaveResult(
  response: Response | undefined,
  data: LessonDto | undefined,
  error: unknown,
): SaveLessonResult {
  if (response?.ok === true && data !== undefined) {
    return { isSuccess: true, lesson: toLessonItem(data) };
  }
  const lessonTitleError = titleError(response, error);
  return {
    isSuccess: false,
    lessonTitleError,
    message: lessonTitleError === undefined ? GENERIC_SAVE_ERROR : null,
  };
}

/** Gọi `GET /api/v1/courses/{courseId}/lessons` (FR-20): Bài học của khóa theo Thứ tự bài học, kèm cờ Xem thử. */
export async function listLessons(courseId: string): Promise<LoadResult<LessonItem[]>> {
  const { data, response } = await getApiV1CoursesByCourseIdLessons({ path: { courseId } });
  if (response?.ok !== true || data === undefined) {
    return { isSuccess: false };
  }
  return { isSuccess: true, value: toLessons(data) };
}

/** Gọi `POST /api/v1/courses/{courseId}/lessons` (FR-20): Bài học mới nằm cuối khóa. */
export async function createLesson(
  courseId: string,
  lessonTitle: string,
): Promise<SaveLessonResult> {
  const { data, response, error } = await postApiV1CoursesByCourseIdLessons({
    path: { courseId },
    body: { lessonTitle },
  });
  return toSaveResult(response, data, error);
}

/** Gọi `PUT /api/v1/courses/{courseId}/lessons/{lessonId}` (FR-20): sửa Tiêu đề bài học. */
export async function updateLesson(
  courseId: string,
  lessonId: string,
  lessonTitle: string,
): Promise<SaveLessonResult> {
  const { data, response, error } = await putApiV1CoursesByCourseIdLessonsByLessonId({
    path: { courseId, lessonId },
    body: { lessonTitle },
  });
  return toSaveResult(response, data, error);
}

/** Gọi `DELETE /api/v1/courses/{courseId}/lessons/{lessonId}` (FR-20): xóa xong server dồn lại Thứ tự bài học. */
export async function deleteLesson(courseId: string, lessonId: string): Promise<ActionResult> {
  const { response } = await deleteApiV1CoursesByCourseIdLessonsByLessonId({
    path: { courseId, lessonId },
  });
  return { isSuccess: response?.ok === true };
}

/** Gọi `PUT /api/v1/courses/{courseId}/lessons/order` (FR-20): gửi đủ Id mọi Bài học theo thứ tự mới, trả danh sách đã lưu. */
export async function reorderLessons(
  courseId: string,
  lessonIds: string[],
): Promise<LoadResult<LessonItem[]>> {
  const { data, response } = await putApiV1CoursesByCourseIdLessonsOrder({
    path: { courseId },
    body: { lessonIds },
  });
  if (response?.ok !== true || data === undefined) {
    return { isSuccess: false };
  }
  return { isSuccess: true, value: toLessons(data) };
}

/** Gọi `PUT /api/v1/courses/{courseId}/lessons/{lessonId}/preview` (FR-45): bật/tắt Bài học xem thử. */
export async function setLessonPreview(
  courseId: string,
  lessonId: string,
  isPreview: boolean,
): Promise<LoadResult<LessonItem>> {
  const { data, response } = await putApiV1CoursesByCourseIdLessonsByLessonIdPreview({
    path: { courseId, lessonId },
    body: { isPreview },
  });
  if (response?.ok !== true || data === undefined) {
    return { isSuccess: false };
  }
  return { isSuccess: true, value: toLessonItem(data) };
}

/** Thứ tự mới sau khi chuyển Bài học từ vị trí `from` sang `to` (0-based); trả `null` nếu không đổi hoặc vị trí sai. */
export function moveLesson<T>(items: readonly T[], from: number, to: number): T[] | null {
  if (from === to || from < 0 || to < 0 || from >= items.length || to >= items.length) {
    return null;
  }
  const next = [...items];
  next.splice(to, 0, ...next.splice(from, 1));
  return next;
}
