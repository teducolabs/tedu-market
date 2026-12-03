import type { LearningLessonDto } from '@tedu-market/api-client';
import { Badge, StatusBadge } from '@tedu-market/ui';
import Link from 'next/link';
import { getLearningPath } from '../../lib/learning/learning-lesson';

function VideoStatusBadge({ status }: { status: string | null }) {
  if (status === 'Processing') {
    return <StatusBadge status="VideoProcessing" />;
  }
  return status === 'Failed' ? <StatusBadge status="VideoFailed" /> : null;
}

/** Danh sách Bài học của Trang học: Bài học đang xem được đánh dấu `aria-current`, kèm nhãn Xem thử và Trạng thái xử lý video (khi chưa sẵn sàng). */
export function LessonList({
  courseId,
  lessons,
  currentLessonId,
}: {
  courseId: string;
  lessons: LearningLessonDto[];
  currentLessonId: string;
}) {
  return (
    <ol className="divide-y divide-border rounded-lg border border-border bg-card">
      {lessons.map((lesson) => {
        const isCurrent = lesson.lessonId === currentLessonId;
        return (
          <li key={lesson.lessonId}>
            <Link
              href={getLearningPath(courseId, lesson.lessonId)}
              aria-current={isCurrent ? 'true' : undefined}
              className={`flex min-h-11 items-center justify-between gap-3 px-4 py-3 outline-none focus-visible:ring-2 focus-visible:ring-primary ${
                isCurrent ? 'bg-primary-tint font-semibold' : 'hover:bg-secondary-tint'
              }`}
            >
              <span className="text-base text-text">
                <span className="mr-2 text-text-muted">{lesson.lessonOrder}.</span>
                {lesson.lessonTitle}
              </span>
              <span className="flex shrink-0 items-center gap-2">
                {lesson.isPreview ? <Badge tone="primary">Xem thử</Badge> : null}
                <VideoStatusBadge status={lesson.videoProcessingStatus} />
              </span>
            </Link>
          </li>
        );
      })}
    </ol>
  );
}
