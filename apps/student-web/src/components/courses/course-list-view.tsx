import type { CourseListData } from '../../lib/courses/fetch-course-list';
import {
  getPageCount,
  hasActiveFilter,
  type CourseListQuery,
} from '../../lib/courses/course-list-query';
import { CourseCard } from './course-card';
import { CourseListEmpty } from './course-list-empty';
import { CourseListFilters } from './course-list-filters';
import { CourseListPagination } from './course-list-pagination';

export interface CourseListViewProps {
  data: CourseListData;
  query: CourseListQuery;
}

/** Nội dung Danh sách khóa học: bộ lọc, lưới thẻ responsive (1/2/3/4 cột, ux.md mục 8), phân trang. */
export function CourseListView({ data, query }: CourseListViewProps) {
  return (
    <>
      <CourseListFilters categories={data.categories} query={query} />
      <div className="mt-8">
        {data.courses.length === 0 ? (
          <CourseListEmpty isFiltered={hasActiveFilter(query)} />
        ) : (
          <>
            <ul className="grid gap-6 sm:grid-cols-2 md:grid-cols-3 lg:grid-cols-4">
              {data.courses.map((course) => (
                <CourseCard key={course.courseId} course={course} />
              ))}
            </ul>
            <CourseListPagination query={query} pageCount={getPageCount(data.totalCount)} />
          </>
        )}
      </div>
    </>
  );
}
