import { getApiV1CoursesBySlug } from '@tedu-market/api-client';
import type { PublishedCourseDetailDto } from '@tedu-market/api-client';
import { cache } from 'react';
import { getApiUrl } from '../api-client';

/** Lỗi tải Chi tiết khóa học; thông điệp không chứa chi tiết nội bộ (để `error.tsx` hiện câu chung). */
export class CourseDetailLoadError extends Error {
  constructor() {
    super('Course detail could not be loaded');
    this.name = 'CourseDetailLoadError';
  }
}

/**
 * Tải Khóa học Đã đăng theo Slug ở Server Component (SSR, NFR-11).
 * Trả `null` khi API báo 404 (không có Slug hoặc khóa chưa Đã đăng); lỗi khác ném `CourseDetailLoadError`.
 * `cache` để `generateMetadata` và trang dùng chung một lần gọi.
 */
export const fetchCourseDetail = cache(
  async (slug: string): Promise<PublishedCourseDetailDto | null> => {
    const result = await getApiV1CoursesBySlug({
      baseUrl: getApiUrl(),
      path: { slug },
    });
    if (result.response?.status === 404) {
      return null;
    }
    if (result.data === undefined) {
      throw new CourseDetailLoadError();
    }
    return result.data;
  },
);
