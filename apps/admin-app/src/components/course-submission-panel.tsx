import { Banner, Button, StatusBadge, showErrorToast, showSuccessToast } from '@tedu-market/ui';
import { CircleAlert, CircleCheck } from 'lucide-react';
import { useEffect, useState } from 'react';
import {
  listCourseRejections,
  resubmitCourse,
  submitCourse,
  type CourseRejectionItem,
} from '../lib/courses/course-approval-api';
import { formatDateTime } from '../lib/courses/course-format';
import type { CourseItem } from '../lib/courses/course-api';
import { listLessons } from '../lib/lessons/lesson-api';
import type { AdminAppRole } from '../lib/sidebar-items';

export const NO_LESSON_MESSAGE = 'Khóa học cần ít nhất 1 Bài học trước khi Gửi duyệt.';
export const UNSAVED_CHANGES_MESSAGE = 'Lưu thay đổi trước khi Gửi duyệt.';
export const WAITING_FOR_ADMIN_MESSAGE = 'Admin sẽ duyệt khóa này. Bạn không cần làm gì thêm.';
const SUBMIT_ERROR_MESSAGE = 'Có sự cố khi Gửi duyệt khóa học. Bạn thử lại sau ít phút.';
const RESUBMIT_ERROR_MESSAGE = 'Có sự cố khi Gửi lại khóa học. Bạn thử lại sau ít phút.';
const STATUS_CHANGED_MESSAGE = 'Trạng thái khóa học đã thay đổi. Trang đã được làm mới.';

export interface CourseSubmissionPanelProps {
  course: CourseItem;
  role: AdminAppRole;
  /** Form còn thay đổi chưa lưu: Gửi duyệt gửi bản đã lưu trên server nên phải lưu trước. */
  isDirty: boolean;
  onCourseChanged: (course: CourseItem) => void;
  /** Khóa không còn ở trạng thái mà panel tưởng: nạp lại khóa từ server. */
  onStale: () => void;
}

type LessonCount = { kind: 'Loading' } | { kind: 'Error' } | { kind: 'Known'; count: number };

/** Gửi duyệt, banner Lý do từ chối kèm Gửi lại và dòng chờ duyệt của một khóa đang sửa (FR-21, FR-49, FR-51). */
export function CourseSubmissionPanel({
  course,
  role,
  isDirty,
  onCourseChanged,
  onStale,
}: CourseSubmissionPanelProps) {
  const [lessonCount, setLessonCount] = useState<LessonCount>({ kind: 'Loading' });
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [rejections, setRejections] = useState<CourseRejectionItem[]>([]);
  const { courseId, status } = course;

  // Lịch sử Lần từ chối chỉ để tham khảo: tải lỗi thì không hiện, không chặn việc Gửi duyệt/Gửi lại.
  useEffect(() => {
    let isCancelled = false;
    void listCourseRejections(courseId).then((result) => {
      if (!isCancelled) {
        setRejections(result.isSuccess ? result.value : []);
      }
    });
    return () => {
      isCancelled = true;
    };
  }, [courseId, status]);

  useEffect(() => {
    if (status !== 'Draft') {
      return;
    }
    let isCancelled = false;
    setLessonCount({ kind: 'Loading' });
    void listLessons(courseId).then((result) => {
      if (!isCancelled) {
        setLessonCount(
          result.isSuccess ? { kind: 'Known', count: result.value.length } : { kind: 'Error' },
        );
      }
    });
    return () => {
      isCancelled = true;
    };
  }, [courseId, status]);

  const run = async (
    action: () => ReturnType<typeof submitCourse>,
    successMessage: (updated: CourseItem) => string,
    errorMessage: string,
  ) => {
    setIsSubmitting(true);
    const result = await action();
    setIsSubmitting(false);
    if (result.isSuccess) {
      showSuccessToast(successMessage(result.course));
      onCourseChanged(result.course);
      return;
    }
    if (result.failure === 'NoLesson') {
      showErrorToast(NO_LESSON_MESSAGE);
      setLessonCount({ kind: 'Known', count: 0 });
      return;
    }
    if (result.failure === 'InvalidStatus') {
      showErrorToast(STATUS_CHANGED_MESSAGE);
      onStale();
      return;
    }
    showErrorToast(errorMessage);
  };

  const submit = () =>
    run(
      () => submitCourse(courseId),
      (updated) => (updated.status === 'Published' ? 'Đã đăng khóa học' : 'Đã gửi duyệt'),
      SUBMIT_ERROR_MESSAGE,
    );
  const resubmit = () =>
    run(
      () => resubmitCourse(courseId),
      () => 'Đã gửi lại',
      RESUBMIT_ERROR_MESSAGE,
    );

  const renderAction = () => {
    if (status === 'Draft') {
      const hasLesson = lessonCount.kind === 'Known' && lessonCount.count > 0;
      const hasNoLesson = lessonCount.kind === 'Known' && lessonCount.count === 0;
      return (
        <div className="flex flex-col gap-3">
          <ul aria-label="Điều kiện Gửi duyệt" className="flex flex-col gap-1 text-sm">
            <li className="flex items-center gap-2 text-text">
              <CircleCheck aria-hidden className="size-4 text-success" />
              Đủ thông tin: Tiêu đề khóa học, Category, Giá
            </li>
            <li className={`flex items-center gap-2 ${hasNoLesson ? 'text-error' : 'text-text'}`}>
              {hasNoLesson ? (
                <CircleAlert aria-hidden className="size-4 text-error" />
              ) : (
                <CircleCheck
                  aria-hidden
                  className={`size-4 ${hasLesson ? 'text-success' : 'text-text-muted'}`}
                />
              )}
              {hasNoLesson ? NO_LESSON_MESSAGE : 'Có ít nhất 1 Bài học'}
            </li>
          </ul>
          {isDirty ? <p className="text-sm text-text-muted">{UNSAVED_CHANGES_MESSAGE}</p> : null}
          <div>
            <Button
              isLoading={isSubmitting}
              disabled={!hasLesson || isDirty}
              onClick={() => void submit()}
            >
              Gửi duyệt
            </Button>
          </div>
        </div>
      );
    }
    if (status === 'PendingApproval') {
      return (
        <Banner tone="warning">
          {role === 'Admin'
            ? 'Khóa học đang chờ duyệt. Vào Duyệt khóa học để Duyệt hoặc Từ chối.'
            : WAITING_FOR_ADMIN_MESSAGE}
        </Banner>
      );
    }
    if (status === 'Rejected') {
      return (
        <div className="flex flex-col gap-3">
          <Banner tone="error">
            <p className="font-medium">Khóa học bị từ chối.</p>
            <p>Lý do từ chối: {course.rejectionReason ?? '—'}</p>
          </Banner>
          {isDirty ? <p className="text-sm text-text-muted">{UNSAVED_CHANGES_MESSAGE}</p> : null}
          <div>
            <Button isLoading={isSubmitting} disabled={isDirty} onClick={() => void resubmit()}>
              Gửi lại
            </Button>
          </div>
        </div>
      );
    }
    return null;
  };

  const action = renderAction();
  return (
    <section
      aria-label="Duyệt khóa học"
      className="flex max-w-2xl flex-col gap-3 rounded-lg border border-border bg-card p-4"
    >
      <div className="flex items-center gap-3">
        <h2 className="text-lg font-semibold text-text">Trạng thái</h2>
        <StatusBadge status={status} />
      </div>
      {action}
      {rejections.length === 0 ? null : (
        <div className="flex flex-col gap-2 border-t border-border pt-3">
          <h3 className="text-sm font-semibold text-text">Lịch sử từ chối</h3>
          <ul aria-label="Lịch sử từ chối" className="flex flex-col gap-2 text-sm">
            {rejections.map((rejection) => (
              <li key={rejection.courseRejectionId}>
                <span className="text-text-muted">{formatDateTime(rejection.rejectedAt)}: </span>
                {rejection.rejectionReason}
              </li>
            ))}
          </ul>
        </div>
      )}
    </section>
  );
}
