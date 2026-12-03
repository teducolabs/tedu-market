import { Badge } from '@tedu-market/ui';
import type { PublishedCourseDetailDto } from '@tedu-market/api-client';
import Image from 'next/image';
import Link from 'next/link';
import { formatPrice } from '../../lib/courses/format-price';
import { getLearningPath } from '../../lib/learning/learning-lesson';
import { PurchaseAction, type PurchaseState } from '../cart/purchase-action';

/** Chi tiết khóa học: thông tin, Giá, danh sách Bài học (nhãn Xem thử), Hồ sơ Instructor (FR-02). */
export function CourseDetailView({
  course,
  purchaseState = 'Guest',
}: {
  course: PublishedCourseDetailDto;
  purchaseState?: PurchaseState;
}) {
  const { instructor } = course;
  const hasInstructorProfile =
    instructor.displayName !== null ||
    instructor.biography !== null ||
    instructor.avatarUrl !== null;
  return (
    <article className="grid gap-8 pb-24 sm:pb-0 lg:grid-cols-3">
      <div className="flex flex-col gap-8 lg:col-span-2">
        <header className="flex flex-col gap-3">
          {course.categoryName === '' ? null : (
            <Badge tone="secondary" className="self-start">
              {course.categoryName}
            </Badge>
          )}
          <h1 className="text-2xl font-bold md:text-3xl">{course.title}</h1>
          {instructor.displayName === null ? null : (
            <p className="text-sm text-text-muted">{instructor.displayName}</p>
          )}
        </header>

        {course.thumbnailUrl === null ? null : (
          // Host thumbnail đổi theo môi trường nên dùng `unoptimized`, tỷ lệ 16:9 cố định (log T36).
          <Image
            src={course.thumbnailUrl}
            alt={course.title}
            width={1280}
            height={720}
            unoptimized
            priority
            className="aspect-video w-full rounded-lg object-cover"
          />
        )}

        {course.description === null || course.description.trim() === '' ? null : (
          <section aria-labelledby="course-description-title" className="flex flex-col gap-3">
            <h2 id="course-description-title" className="text-xl font-semibold">
              Mô tả khóa học
            </h2>
            <p className="whitespace-pre-line text-base text-text">{course.description}</p>
          </section>
        )}

        <section aria-labelledby="course-lessons-title" className="flex flex-col gap-3">
          <h2 id="course-lessons-title" className="text-xl font-semibold">
            Danh sách bài học
          </h2>
          {course.lessons.length === 0 ? (
            <p className="text-text-muted">Khóa học chưa có bài học.</p>
          ) : (
            <ol className="divide-y divide-border rounded-lg border border-border bg-card">
              {course.lessons.map((lesson) => (
                <li
                  key={lesson.lessonId}
                  className="flex items-center justify-between gap-3 px-4 py-3"
                >
                  <span className="text-base text-text">
                    <span className="mr-2 text-text-muted">{lesson.lessonOrder}.</span>
                    {lesson.isPreview ? (
                      <Link
                        href={getLearningPath(course.courseId, lesson.lessonId)}
                        className="text-primary hover:underline"
                      >
                        {lesson.lessonTitle}
                      </Link>
                    ) : (
                      lesson.lessonTitle
                    )}
                  </span>
                  {lesson.isPreview ? <Badge tone="primary">Xem thử</Badge> : null}
                </li>
              ))}
            </ol>
          )}
        </section>
      </div>

      <aside className="flex flex-col gap-6 lg:sticky lg:top-6 lg:self-start">
        {/* Dưới `sm`: thanh dính đáy có Giá và nút mua (ux.md mục 8). */}
        <div className="fixed inset-x-0 bottom-0 z-30 flex flex-col gap-3 border-t border-border bg-card p-3 sm:static sm:rounded-lg sm:border sm:p-4">
          <p className="text-2xl font-bold text-primary">{formatPrice(course.price)}</p>
          <PurchaseAction
            state={purchaseState}
            courseId={course.courseId}
            returnPath={`/courses/${course.slug}`}
          />
        </div>
        {hasInstructorProfile ? (
          <section
            aria-labelledby="course-instructor-title"
            className="flex flex-col gap-3 rounded-lg border border-border bg-card p-4"
          >
            <h2 id="course-instructor-title" className="text-xl font-semibold">
              Instructor
            </h2>
            <div className="flex items-center gap-3">
              {instructor.avatarUrl === null ? null : (
                <Image
                  src={instructor.avatarUrl}
                  alt=""
                  width={48}
                  height={48}
                  unoptimized
                  className="size-12 rounded-full object-cover"
                />
              )}
              {instructor.displayName === null ? null : (
                <p className="text-lg font-semibold">{instructor.displayName}</p>
              )}
            </div>
            {instructor.biography === null ? null : (
              <p className="whitespace-pre-line text-sm text-text-muted">{instructor.biography}</p>
            )}
          </section>
        ) : null}
      </aside>
    </article>
  );
}
