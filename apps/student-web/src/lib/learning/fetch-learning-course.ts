import { getApiV1CoursesByCourseIdLearning } from '@tedu-market/api-client';
import type { LearningCourseDto } from '@tedu-market/api-client';
import { getApiUrl } from '../api-client';
import { getAuthorizedRequestOptions } from '../session/authorized-request';

/** Lỗi tải Trang học; thông điệp không chứa chi tiết nội bộ (để `error.tsx` hiện câu chung). */
export class LearningCourseLoadError extends Error {
  constructor() {
    super('Learning course could not be loaded');
    this.name = 'LearningCourseLoadError';
  }
}

/**
 * Tải Khóa học và danh sách Bài học kèm trạng thái Video cho Trang học (FR-16, FR-35).
 * Gửi kèm token của Học viên nếu có (để API biết Enrollment); Khách vẫn gọi được.
 * Trả `null` khi API báo 404 (không có khóa, hoặc khóa không còn Đã đăng mà người gọi không có Enrollment).
 */
export async function fetchLearningCourse(courseId: string): Promise<LearningCourseDto | null> {
  const options = (await getAuthorizedRequestOptions()) ?? { baseUrl: getApiUrl() };
  const result = await getApiV1CoursesByCourseIdLearning({ ...options, path: { courseId } });
  if (result.response?.status === 404) {
    return null;
  }
  if (result.data === undefined) {
    throw new LearningCourseLoadError();
  }
  return result.data;
}
