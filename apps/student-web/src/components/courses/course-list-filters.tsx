import { Button } from '@tedu-market/ui';
import type { CategoryDto } from '@tedu-market/api-client';
import Link from 'next/link';
import {
  COURSE_SORT_LABELS,
  COURSE_SORTS,
  SEARCH_TEXT_MAX_LENGTH,
  type CourseListQuery,
} from '../../lib/courses/course-list-query';

const FIELD_CLASS =
  'min-h-11 w-full rounded-lg border border-border-input bg-card px-3 text-base md:min-h-9';

export interface CourseListFiltersProps {
  categories: CategoryDto[];
  query: CourseListQuery;
}

/** Form GET: Từ khóa tìm kiếm, Category, sắp xếp. Hoạt động không cần JavaScript, URL chia sẻ được. */
export function CourseListFilters({ categories, query }: CourseListFiltersProps) {
  const selectedSort = query.sort ?? (query.searchText === null ? 'newest' : 'relevance');
  return (
    <form
      method="get"
      action="/courses"
      role="search"
      aria-label="Lọc khóa học"
      className="grid gap-4 sm:grid-cols-2 lg:grid-cols-[2fr_1fr_1fr_auto] lg:items-end"
    >
      <div className="flex flex-col gap-1">
        <label htmlFor="course-search" className="text-sm font-medium">
          Từ khóa
        </label>
        <input
          id="course-search"
          type="search"
          name="search"
          defaultValue={query.searchText ?? ''}
          maxLength={SEARCH_TEXT_MAX_LENGTH}
          placeholder="Tìm khóa học"
          className={FIELD_CLASS}
        />
      </div>
      <div className="flex flex-col gap-1">
        <label htmlFor="course-category" className="text-sm font-medium">
          Category
        </label>
        <select
          id="course-category"
          name="category"
          defaultValue={query.categoryId ?? ''}
          className={FIELD_CLASS}
        >
          <option value="">Tất cả</option>
          {categories.map((category) => (
            <option key={category.categoryId} value={category.categoryId}>
              {category.name}
            </option>
          ))}
        </select>
      </div>
      <div className="flex flex-col gap-1">
        <label htmlFor="course-sort" className="text-sm font-medium">
          Sắp xếp
        </label>
        <select id="course-sort" name="sort" defaultValue={selectedSort} className={FIELD_CLASS}>
          {COURSE_SORTS.filter((sort) => sort !== 'relevance' || query.searchText !== null).map(
            (sort) => (
              <option key={sort} value={sort}>
                {COURSE_SORT_LABELS[sort]}
              </option>
            ),
          )}
        </select>
      </div>
      <div className="flex items-center gap-2">
        <Button type="submit" tone="primary">
          Áp dụng
        </Button>
        {query.categoryId !== null || query.searchText !== null ? (
          <Link
            href="/courses"
            className="inline-flex min-h-11 items-center rounded-lg px-3 text-sm font-medium text-primary hover:bg-primary-tint md:min-h-9"
          >
            Xóa bộ lọc
          </Link>
        ) : null}
      </div>
    </form>
  );
}
