import { getApiV1MyCourses } from '@tedu-market/api-client';
import type { MyCourseDto } from '@tedu-market/api-client';
import { getAuthorizedRequestOptions } from '../session/authorized-request';

/** Lỗi tải Khóa học của tôi; thông điệp không chứa chi tiết nội bộ (để `error.tsx` hiện câu chung). */
export class MyCoursesLoadError extends Error {
  constructor() {
    super('My courses could not be loaded');
    this.name = 'MyCoursesLoadError';
  }
}

/**
 * Tải Khóa học của tôi của Học viên đang đăng nhập (FR-15): chỉ khóa có Enrollment của chính họ.
 * Trả `null` với Khách (401/403); lỗi khác ném `MyCoursesLoadError`.
 */
export async function fetchMyCourses(): Promise<MyCourseDto[] | null> {
  const options = await getAuthorizedRequestOptions();
  if (options === null) {
    return null;
  }
  const result = await getApiV1MyCourses(options);
  const status = result.response?.status;
  if (status === 401 || status === 403) {
    return null;
  }
  if (result.data === undefined) {
    throw new MyCoursesLoadError();
  }
  return result.data;
}
