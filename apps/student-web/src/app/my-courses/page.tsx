import type { Metadata } from 'next';
import { redirect } from 'next/navigation';
import { MyCoursesView } from '../../components/my-courses/my-courses-view';
import { fetchMyCourses } from '../../lib/enrollment/fetch-my-courses';

export const metadata: Metadata = { title: 'Khóa học của tôi', robots: { index: false } };

/** Khóa học của tôi `/my-courses` (cần đăng nhập, FR-15): `proxy.ts` đã chuyển Khách sang Đăng nhập bằng Google. */
export default async function MyCoursesPage() {
  const courses = await fetchMyCourses();
  if (courses === null) {
    redirect('/sign-in?returnTo=%2Fmy-courses');
  }
  return (
    <section aria-labelledby="my-courses-title" className="flex flex-col gap-6">
      <h1 id="my-courses-title" className="text-2xl font-bold md:text-3xl">
        Khóa học của tôi
      </h1>
      <MyCoursesView courses={courses} />
    </section>
  );
}
