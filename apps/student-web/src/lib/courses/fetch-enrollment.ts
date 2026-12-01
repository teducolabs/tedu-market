import { getApiV1MyCourses } from '@tedu-market/api-client';
import { getAuthorizedRequestOptions } from '../session/authorized-request';

/**
 * Học viên đang đăng nhập đã có Enrollment của khóa chưa (FR-30): quyết định nút Vào học hay Thêm vào giỏ.
 * Khách, lỗi tải hoặc tài khoản không có Khóa học của tôi đều trả `false`; Giỏ hàng và Checkout vẫn chặn khóa đã mua phía API.
 */
export async function hasEnrollment(courseId: string): Promise<boolean> {
  const options = await getAuthorizedRequestOptions();
  if (options === null) {
    return false;
  }
  const result = await getApiV1MyCourses(options);
  return result.data?.some((course) => course.courseId === courseId) ?? false;
}
