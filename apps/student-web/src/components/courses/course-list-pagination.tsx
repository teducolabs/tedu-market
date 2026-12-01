import Link from 'next/link';
import { buildCourseListUrl, type CourseListQuery } from '../../lib/courses/course-list-query';

const LINK_CLASS =
  'inline-flex min-h-11 items-center rounded-lg border border-border bg-card px-4 text-sm font-medium hover:bg-secondary-tint md:min-h-9';

/** Phân trang bằng liên kết (Server Component, không cần JavaScript). */
export function CourseListPagination({
  query,
  pageCount,
}: {
  query: CourseListQuery;
  pageCount: number;
}) {
  if (pageCount <= 1) {
    return null;
  }
  const previous = { ...query, pageNumber: query.pageNumber - 1 };
  const next = { ...query, pageNumber: query.pageNumber + 1 };
  return (
    <nav aria-label="Phân trang" className="mt-8 flex items-center justify-center gap-4">
      {query.pageNumber > 1 ? (
        <Link href={buildCourseListUrl(previous)} rel="prev" className={LINK_CLASS}>
          Trang trước
        </Link>
      ) : null}
      <span className="text-sm text-text-muted" aria-current="page">
        Trang {query.pageNumber} / {pageCount}
      </span>
      {query.pageNumber < pageCount ? (
        <Link href={buildCourseListUrl(next)} rel="next" className={LINK_CLASS}>
          Trang sau
        </Link>
      ) : null}
    </nav>
  );
}
