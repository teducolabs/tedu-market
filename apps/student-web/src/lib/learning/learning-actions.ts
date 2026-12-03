'use server';

import {
  postApiV1CoursesByCourseIdLessonsByLessonIdPlaybackToken,
  postApiV1CoursesByCourseIdLessonsByLessonIdVideoErrorReports,
} from '@tedu-market/api-client';
import { getApiUrl } from '../api-client';
import { readProblemDetails } from '../cart/cart-error-messages';
import { getAuthorizedRequestOptions } from '../session/authorized-request';

export type PlaybackResult =
  { status: 'Ready'; playlistUrl: string } | { status: 'NotReady' | 'Forbidden' | 'Failed' };

export type ReportResult = { isSuccess: boolean };

/**
 * Xin Token phát cho một Bài học (FR-16, FR-34, FR-46). Gọi ở server để token đăng nhập không ra trình duyệt (NFR-06);
 * Token phát nằm trong đường dẫn playlist nên trình duyệt tải thẳng từ API không cần header.
 */
export async function requestPlayback(courseId: string, lessonId: string): Promise<PlaybackResult> {
  const options = (await getAuthorizedRequestOptions()) ?? { baseUrl: getApiUrl() };
  const result = await postApiV1CoursesByCourseIdLessonsByLessonIdPlaybackToken({
    ...options,
    path: { courseId, lessonId },
  });
  if (result.data !== undefined) {
    return { status: 'Ready', playlistUrl: `${getApiUrl()}${result.data.playlistUrl}` };
  }
  const status = result.response?.status;
  if (status === 400 && readProblemDetails(result.error).errorCode === 'VIDEO_NOT_READY') {
    return { status: 'NotReady' };
  }
  return { status: status === 401 || status === 403 ? 'Forbidden' : 'Failed' };
}

/** Học viên gửi Báo lỗi video cho Bài học có Video lỗi (FR-50); gửi lại cho cùng Bài học vẫn thành công phía API. */
export async function sendVideoErrorReport(
  courseId: string,
  lessonId: string,
): Promise<ReportResult> {
  const options = await getAuthorizedRequestOptions();
  if (options === null) {
    return { isSuccess: false };
  }
  const result = await postApiV1CoursesByCourseIdLessonsByLessonIdVideoErrorReports({
    ...options,
    path: { courseId, lessonId },
  });
  return { isSuccess: result.data !== undefined };
}
