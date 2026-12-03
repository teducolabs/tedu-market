import type { LearningCourseDto } from '@tedu-market/api-client';
import { Banner } from '@tedu-market/ui';
import Link from 'next/link';
import { SIGN_IN_PATH } from '../../lib/oidc/oidc-options';
import { getLearningPath, getLessonAccess, pickLesson } from '../../lib/learning/learning-lesson';
import { AutoRefresh } from './auto-refresh';
import { LessonList } from './lesson-list';
import { LessonPlayer } from './lesson-player';

/** Chu kỳ đọc lại Trang học khi còn Video Đang xử lý (worker ffmpeg thăm dò 5 giây). */
export const PROCESSING_REFRESH_MS = 5000;

const LINK_CLASS =
  'inline-flex min-h-11 items-center justify-center rounded-lg bg-primary px-4 text-sm font-medium text-white hover:bg-primary-strong md:min-h-9';

/**
 * Trang học: Video bên trái/trên, danh sách Bài học bên phải/dưới (ux.md mục 8).
 * Khóa đang chờ duyệt lại hay bị ẩn vẫn học được với Học viên có Enrollment và không hiện banner nào (FR-16, FR-49).
 */
export function LearningView({
  course,
  lessonId,
  isSignedIn,
}: {
  course: LearningCourseDto;
  lessonId: string | undefined;
  isSignedIn: boolean;
}) {
  const lesson = pickLesson(course.lessons, lessonId);
  const access = lesson === null ? null : getLessonAccess(lesson, course.hasEnrollment, isSignedIn);
  const hasProcessingVideo = course.lessons.some(
    (item) => item.videoProcessingStatus === 'Processing',
  );
  return (
    <div className="flex flex-col gap-6">
      {/* Video xử lý xong thì Học viên thấy ngay, không phải tải lại trang. */}
      {hasProcessingVideo ? <AutoRefresh intervalMs={PROCESSING_REFRESH_MS} /> : null}
      <div className="flex flex-col gap-1">
        <h1 className="text-2xl font-bold md:text-3xl">{course.title}</h1>
        <Link href={`/courses/${course.slug}`} className="text-sm text-primary hover:underline">
          Chi tiết khóa học
        </Link>
      </div>
      {lesson === null ? (
        <p className="text-text-muted">Khóa học chưa có bài học.</p>
      ) : (
        <div className="grid gap-6 lg:grid-cols-[minmax(0,2fr)_minmax(0,1fr)]">
          <section aria-labelledby="lesson-title" className="flex flex-col gap-4">
            {access === 'Playable' ? (
              <LessonPlayer
                key={lesson.lessonId}
                courseId={course.courseId}
                lessonId={lesson.lessonId}
                videoProcessingStatus={lesson.videoProcessingStatus}
                canSendReport={course.hasEnrollment}
                hasReportedVideoError={lesson.hasReportedVideoError}
              />
            ) : (
              <div className="flex flex-col items-start gap-4">
                <Banner tone="warning">
                  {access === 'SignInRequired'
                    ? 'Bài học này không xem thử. Đăng nhập bằng Google để học nếu bạn đã mua khóa học.'
                    : 'Bạn cần mua khóa học này để xem bài học'}
                </Banner>
                {access === 'SignInRequired' ? (
                  <form method="get" action={SIGN_IN_PATH}>
                    <input
                      type="hidden"
                      name="returnTo"
                      value={getLearningPath(course.courseId, lesson.lessonId)}
                    />
                    <button type="submit" className={LINK_CLASS}>
                      Đăng nhập bằng Google
                    </button>
                  </form>
                ) : (
                  <Link href={`/courses/${course.slug}`} className={LINK_CLASS}>
                    Xem khóa học
                  </Link>
                )}
              </div>
            )}
            <h2 id="lesson-title" className="text-xl font-semibold">
              {lesson.lessonTitle}
            </h2>
          </section>
          <section aria-labelledby="lesson-list-title" className="flex flex-col gap-3">
            <h2 id="lesson-list-title" className="text-xl font-semibold">
              Danh sách bài học
            </h2>
            <LessonList
              courseId={course.courseId}
              lessons={course.lessons}
              currentLessonId={lesson.lessonId}
            />
          </section>
        </div>
      )}
    </div>
  );
}
