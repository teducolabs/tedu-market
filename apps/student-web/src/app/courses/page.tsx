import type { Metadata } from 'next';
import { CourseListView } from '../../components/courses/course-list-view';
import { parseCourseListQuery } from '../../lib/courses/course-list-query';
import { fetchCourseList } from '../../lib/courses/fetch-course-list';

export const metadata: Metadata = {
  // Template ở layout không áp cho trang cùng segment nên ghi rõ tên site.
  title: { absolute: 'Danh sách khóa học | TEDU Market' },
  description: 'Danh sách khóa học lập trình và công nghệ của TEDU Market.',
  alternates: { canonical: '/courses' },
};

/** Danh sách khóa học `/courses` (FR-01, FR-44): render phía server theo query string. */
export default async function CourseListPage({
  searchParams,
}: {
  searchParams: Promise<Record<string, string | string[] | undefined>>;
}) {
  const query = parseCourseListQuery(await searchParams);
  const data = await fetchCourseList(query);
  return (
    <section aria-labelledby="course-list-title">
      <h1 id="course-list-title" className="mb-6 text-2xl font-bold md:text-3xl">
        Danh sách khóa học
      </h1>
      <CourseListView data={data} query={query} />
    </section>
  );
}
