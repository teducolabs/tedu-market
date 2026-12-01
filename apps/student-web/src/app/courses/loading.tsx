import { CourseListSkeleton } from '../../components/courses/course-list-skeleton';

export default function CourseListLoading() {
  return (
    <section aria-label="Danh sách khóa học">
      <CourseListSkeleton />
    </section>
  );
}
