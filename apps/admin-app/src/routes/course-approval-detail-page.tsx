import { Badge, Banner, Button, DelayedSkeleton, Skeleton, StatusBadge } from '@tedu-market/ui';
import { useEffect, useState } from 'react';
import { useNavigate, useParams } from 'react-router';
import { CourseReviewActions } from '../components/course-review-actions';
import { listCategories } from '../lib/categories/category-api';
import { getCourse, listInstructorOptions, type CourseItem } from '../lib/courses/course-api';
import { formatPrice } from '../lib/courses/course-format';
import { listLessons, type LessonItem } from '../lib/lessons/lesson-api';

const LOAD_ERROR_MESSAGE = 'Có sự cố khi tải dữ liệu. Bạn thử lại sau ít phút.';

type LoadState =
  | { kind: 'Loading' }
  | { kind: 'Error' }
  | {
      kind: 'Success';
      course: CourseItem;
      lessons: LessonItem[];
      categoryName: string;
      instructorLabel: string | null;
    };

/** Xem đủ thông tin và Bài học của một khóa trước khi Duyệt/Từ chối (FR-36, FR-49). */
export function CourseApprovalDetailPage() {
  const navigate = useNavigate();
  const { courseId } = useParams();
  const [reloadCount, setReloadCount] = useState(0);
  const [state, setState] = useState<LoadState>({ kind: 'Loading' });

  useEffect(() => {
    if (courseId === undefined) {
      return;
    }
    let isCancelled = false;
    setState({ kind: 'Loading' });
    void Promise.all([
      getCourse(courseId),
      listLessons(courseId),
      listCategories(),
      listInstructorOptions(),
    ]).then(([course, lessons, categories, instructors]) => {
      if (isCancelled) {
        return;
      }
      if (!course.isSuccess || !lessons.isSuccess || !categories.isSuccess) {
        setState({ kind: 'Error' });
        return;
      }
      const loaded = course.value;
      setState({
        kind: 'Success',
        course: loaded,
        lessons: lessons.value,
        categoryName:
          categories.value.find((item) => item.categoryId === loaded.categoryId)?.name ?? '—',
        // Danh sách Instructor chỉ bổ sung tên; lỗi tải không chặn việc duyệt.
        instructorLabel: instructors.isSuccess
          ? (instructors.value.find(
              (item) => item.instructorProfileId === loaded.instructorProfileId,
            )?.label ?? null)
          : null,
      });
    });
    return () => {
      isCancelled = true;
    };
  }, [courseId, reloadCount]);

  const backToQueue = () => void navigate('/course-approvals');

  const renderBody = () => {
    if (state.kind === 'Loading') {
      return (
        <DelayedSkeleton>
          <div className="flex max-w-2xl flex-col gap-4">
            <Skeleton className="h-10" />
            <Skeleton className="h-24" />
            <Skeleton className="h-10" />
          </div>
        </DelayedSkeleton>
      );
    }
    if (state.kind === 'Error') {
      return (
        <div className="flex flex-col gap-3">
          <Banner tone="error">{LOAD_ERROR_MESSAGE}</Banner>
          <div className="flex gap-3">
            <Button
              tone="secondary"
              onClick={() => {
                setReloadCount((count) => count + 1);
              }}
            >
              Thử lại
            </Button>
            <Button tone="secondary" onClick={backToQueue}>
              Quay lại
            </Button>
          </div>
        </div>
      );
    }
    const { course, lessons, categoryName, instructorLabel } = state;
    return (
      <div className="flex max-w-2xl flex-col gap-6">
        <div className="flex flex-col gap-3 rounded-lg border border-border bg-card p-4">
          <div className="flex items-center gap-3">
            <h2 className="text-lg font-semibold text-text">{course.title}</h2>
            <StatusBadge status={course.status} />
          </div>
          {course.thumbnailUrl ? (
            // eslint-disable-next-line @next/next/no-img-element -- AdminApp dùng Vite, không có next/image
            <img
              src={course.thumbnailUrl}
              alt={course.title}
              className="aspect-video w-60 rounded-lg border border-border object-cover"
            />
          ) : null}
          <dl className="grid grid-cols-[8rem_1fr] gap-y-2 text-sm">
            <dt className="text-text-muted">Instructor</dt>
            <dd>{instructorLabel ?? '—'}</dd>
            <dt className="text-text-muted">Category</dt>
            <dd>{categoryName}</dd>
            <dt className="text-text-muted">Giá</dt>
            <dd>{formatPrice(course.price)}</dd>
            <dt className="text-text-muted">Mô tả khóa học</dt>
            <dd className="whitespace-pre-line">
              {course.description === '' ? '—' : course.description}
            </dd>
          </dl>
        </div>
        <section
          aria-label="Bài học của khóa"
          className="flex flex-col gap-2 rounded-lg border border-border bg-card p-4"
        >
          <h2 className="text-lg font-semibold text-text">Bài học</h2>
          <ol className="flex flex-col gap-2 text-sm">
            {lessons.map((lesson) => (
              <li key={lesson.lessonId} className="flex items-center gap-2">
                <span className="text-text-muted">{lesson.lessonOrder}.</span>
                <span>{lesson.lessonTitle}</span>
                {lesson.isPreview ? <Badge tone="primary">Xem thử</Badge> : null}
              </li>
            ))}
          </ol>
        </section>
        {course.status === 'PendingApproval' ? (
          <div className="flex gap-3">
            <CourseReviewActions
              courseId={course.courseId}
              title={course.title}
              onProcessed={backToQueue}
            />
          </div>
        ) : (
          <Banner tone="warning">Khóa học này không còn chờ duyệt.</Banner>
        )}
      </div>
    );
  };

  return (
    <div className="flex flex-col gap-6">
      <div className="flex items-center justify-between">
        <h1 className="text-2xl font-semibold text-text">Duyệt khóa học</h1>
        <Button tone="secondary" onClick={backToQueue}>
          Quay lại hàng đợi
        </Button>
      </div>
      {renderBody()}
    </div>
  );
}
