import { getApiV1Categories, getApiV1Courses } from '@tedu-market/api-client';
import type { CategoryDto, PublishedCourseSummaryDto } from '@tedu-market/api-client';
import { getApiUrl } from '../api-client';
import { COURSE_LIST_PAGE_SIZE, type CourseListQuery } from './course-list-query';

export interface CourseListData {
  courses: PublishedCourseSummaryDto[];
  categories: CategoryDto[];
  totalCount: number;
}

/** Lỗi tải Danh sách khóa học; thông điệp không chứa chi tiết nội bộ (để `error.tsx` hiện câu chung). */
export class CourseListLoadError extends Error {
  constructor() {
    super('Course list could not be loaded');
    this.name = 'CourseListLoadError';
  }
}

/** Tải Khóa học Đã đăng và Category ở Server Component (SSR, NFR-03, NFR-11). */
export async function fetchCourseList(query: CourseListQuery): Promise<CourseListData> {
  const apiUrl = getApiUrl();
  const [coursesResult, categoriesResult] = await Promise.all([
    getApiV1Courses({
      baseUrl: apiUrl,
      query: {
        categoryId: query.categoryId ?? undefined,
        q: query.searchText ?? undefined,
        sort: query.sort ?? undefined,
        pageNumber: query.pageNumber,
        pageSize: COURSE_LIST_PAGE_SIZE,
      },
    }),
    getApiV1Categories({ baseUrl: apiUrl }),
  ]);
  if (coursesResult.data === undefined || categoriesResult.data === undefined) {
    throw new CourseListLoadError();
  }
  return {
    courses: coursesResult.data.items,
    categories: categoriesResult.data,
    totalCount: Number(coursesResult.data.totalCount),
  };
}
