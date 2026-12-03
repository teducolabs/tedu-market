import type { MyCourseDto } from '@tedu-market/api-client';
import Image from 'next/image';
import Link from 'next/link';
import { MyCoursesEmpty } from './my-courses-empty';

function MyCourseCard({ course }: { course: MyCourseDto }) {
  return (
    <li className="overflow-hidden rounded-lg border border-border bg-card focus-within:ring-2 focus-within:ring-primary">
      {/* Trang học chưa có (T58): tạm vào Chi tiết khóa học, nơi có nút Vào học. */}
      <Link href={`/courses/${course.slug}`} className="flex h-full flex-col outline-none">
        {course.thumbnailUrl === null ? (
          <div aria-hidden className="aspect-video w-full bg-secondary-tint" />
        ) : (
          <Image
            src={course.thumbnailUrl}
            alt={course.title}
            width={640}
            height={360}
            unoptimized
            className="aspect-video w-full object-cover"
          />
        )}
        <div className="flex flex-1 flex-col gap-2 p-4">
          <h2 className="line-clamp-2 text-lg font-semibold text-text">{course.title}</h2>
          {course.instructorDisplayName === null ? null : (
            <p className="text-sm text-text-muted">{course.instructorDisplayName}</p>
          )}
        </div>
      </Link>
    </li>
  );
}

/** Khóa học của tôi: lưới thẻ các khóa Học viên có Enrollment; chưa có thì trạng thái rỗng (ux.md luồng Học). */
export function MyCoursesView({ courses }: { courses: MyCourseDto[] }) {
  if (courses.length === 0) {
    return <MyCoursesEmpty />;
  }
  return (
    <ul className="grid gap-6 sm:grid-cols-2 md:grid-cols-3 xl:grid-cols-4">
      {courses.map((course) => (
        <MyCourseCard key={course.courseId} course={course} />
      ))}
    </ul>
  );
}
