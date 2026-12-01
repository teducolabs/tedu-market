import {
  Badge,
  Banner,
  Button,
  ConfirmDialog,
  DelayedSkeleton,
  EmptyState,
  FormField,
  Input,
  Skeleton,
  showErrorToast,
  showSuccessToast,
} from '@tedu-market/ui';
import { ArrowDown, ArrowUp, GripVertical } from 'lucide-react';
import { useCallback, useEffect, useRef, useState, type SyntheticEvent } from 'react';
import { useNavigate, useParams } from 'react-router';
import { LessonVideo } from '../components/lesson-video';
import { getCourse } from '../lib/courses/course-api';
import {
  LESSON_TITLE_MAX_LENGTH,
  createLesson,
  deleteLesson,
  listLessons,
  moveLesson,
  reorderLessons,
  setLessonPreview,
  updateLesson,
  type LessonItem,
} from '../lib/lessons/lesson-api';

const LOAD_ERROR_MESSAGE = 'Có sự cố khi tải dữ liệu. Bạn thử lại sau ít phút.';
const REORDER_ERROR_MESSAGE = 'Không thể lưu thứ tự Bài học. Bạn thử lại sau ít phút.';
const PREVIEW_ERROR_MESSAGE = 'Không thể đổi Bài học xem thử. Bạn thử lại sau ít phút.';
const DELETE_ERROR_MESSAGE = 'Không thể xóa Bài học. Bạn thử lại sau ít phút.';
export const REQUIRED_TITLE_MESSAGE = 'Bạn cần nhập Tiêu đề bài học';

type LoadState =
  | { kind: 'Loading' }
  | { kind: 'Error' }
  | { kind: 'Success'; courseTitle: string; lessons: LessonItem[] };

/** Màn hình Bài học của một Khóa học (FR-20, FR-45): thêm, sửa, xóa, kéo thả sắp xếp, đánh dấu Xem thử. */
export function LessonsPage() {
  const navigate = useNavigate();
  const { courseId = '' } = useParams();
  const addFormRef = useRef<HTMLFormElement>(null);
  const listRef = useRef<HTMLUListElement>(null);
  const focusAddInput = () => addFormRef.current?.querySelector<HTMLInputElement>('input')?.focus();
  const [reloadCount, setReloadCount] = useState(0);
  const [state, setState] = useState<LoadState>({ kind: 'Loading' });
  const [newTitle, setNewTitle] = useState('');
  const [addError, setAddError] = useState<string | undefined>(undefined);
  const [isAdding, setIsAdding] = useState(false);
  const [editing, setEditing] = useState<{ lessonId: string; title: string } | null>(null);
  const [editError, setEditError] = useState<string | undefined>(undefined);
  const [isSavingEdit, setIsSavingEdit] = useState(false);
  const [pendingDelete, setPendingDelete] = useState<LessonItem | null>(null);
  const [isDeleting, setIsDeleting] = useState(false);
  const [isReordering, setIsReordering] = useState(false);
  const [draggedIndex, setDraggedIndex] = useState<number | null>(null);

  useEffect(() => {
    let isCancelled = false;
    setState({ kind: 'Loading' });
    void Promise.all([getCourse(courseId), listLessons(courseId)]).then(([course, lessons]) => {
      if (isCancelled) {
        return;
      }
      setState(
        course.isSuccess && lessons.isSuccess
          ? { kind: 'Success', courseTitle: course.value.title, lessons: lessons.value }
          : { kind: 'Error' },
      );
    });
    return () => {
      isCancelled = true;
    };
  }, [courseId, reloadCount]);

  const editingLessonId = editing?.lessonId;
  useEffect(() => {
    if (editingLessonId !== undefined) {
      listRef.current?.querySelector<HTMLInputElement>('form input')?.focus();
    }
  }, [editingLessonId]);

  const reload = useCallback(() => {
    setReloadCount((count) => count + 1);
  }, []);

  const setLessons = (lessons: LessonItem[]) => {
    setState((current) => (current.kind === 'Success' ? { ...current, lessons } : current));
  };

  const addLesson = async (event: SyntheticEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (state.kind !== 'Success') {
      return;
    }
    if (newTitle.trim() === '') {
      setAddError(REQUIRED_TITLE_MESSAGE);
      queueMicrotask(focusAddInput);
      return;
    }
    setAddError(undefined);
    setIsAdding(true);
    const result = await createLesson(courseId, newTitle);
    setIsAdding(false);
    if (result.isSuccess) {
      showSuccessToast('Đã lưu');
      setNewTitle('');
      setLessons([...state.lessons, result.lesson]);
      return;
    }
    setAddError(result.lessonTitleError);
    if (result.message !== null) {
      showErrorToast(result.message);
    }
    queueMicrotask(focusAddInput);
  };

  const saveEdit = async (event: SyntheticEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (state.kind !== 'Success' || editing === null) {
      return;
    }
    if (editing.title.trim() === '') {
      setEditError(REQUIRED_TITLE_MESSAGE);
      return;
    }
    setEditError(undefined);
    setIsSavingEdit(true);
    const result = await updateLesson(courseId, editing.lessonId, editing.title);
    setIsSavingEdit(false);
    if (result.isSuccess) {
      showSuccessToast('Đã lưu');
      setLessons(
        state.lessons.map((lesson) =>
          lesson.lessonId === result.lesson.lessonId ? result.lesson : lesson,
        ),
      );
      setEditing(null);
      return;
    }
    setEditError(result.lessonTitleError);
    if (result.message !== null) {
      showErrorToast(result.message);
    }
  };

  const confirmDelete = async () => {
    if (state.kind !== 'Success' || pendingDelete === null) {
      return;
    }
    setIsDeleting(true);
    const result = await deleteLesson(courseId, pendingDelete.lessonId);
    if (result.isSuccess) {
      // Server dồn lại Thứ tự bài học nên nạp lại danh sách thay vì tự tính.
      const lessons = await listLessons(courseId);
      setLessons(
        lessons.isSuccess
          ? lessons.value
          : state.lessons.filter((lesson) => lesson.lessonId !== pendingDelete.lessonId),
      );
      showSuccessToast('Đã xóa Bài học');
    } else {
      showErrorToast(DELETE_ERROR_MESSAGE);
    }
    setIsDeleting(false);
    setPendingDelete(null);
  };

  /** Đổi thứ tự ngay trên màn hình, lưu bằng một lần gọi; lỗi thì trả về thứ tự cũ. */
  const move = async (from: number, to: number) => {
    if (state.kind !== 'Success' || isReordering) {
      return;
    }
    const next = moveLesson(state.lessons, from, to);
    if (next === null) {
      return;
    }
    const previous = state.lessons;
    setLessons(next.map((lesson, index) => ({ ...lesson, lessonOrder: index + 1 })));
    setIsReordering(true);
    const result = await reorderLessons(
      courseId,
      next.map((lesson) => lesson.lessonId),
    );
    setIsReordering(false);
    if (result.isSuccess) {
      setLessons(result.value);
      return;
    }
    setLessons(previous);
    showErrorToast(REORDER_ERROR_MESSAGE);
  };

  const togglePreview = async (lesson: LessonItem, isPreview: boolean) => {
    if (state.kind !== 'Success') {
      return;
    }
    const result = await setLessonPreview(courseId, lesson.lessonId, isPreview);
    if (result.isSuccess) {
      setState((current) =>
        current.kind === 'Success'
          ? {
              ...current,
              lessons: current.lessons.map((item) =>
                item.lessonId === result.value.lessonId ? result.value : item,
              ),
            }
          : current,
      );
      return;
    }
    showErrorToast(PREVIEW_ERROR_MESSAGE);
  };

  const renderLesson = (lesson: LessonItem, index: number, count: number) => {
    const isEditingThis = editing?.lessonId === lesson.lessonId;
    return (
      <li
        key={lesson.lessonId}
        draggable={!isEditingThis && !isReordering}
        onDragStart={(event) => {
          event.dataTransfer.effectAllowed = 'move';
          // Firefox chỉ bắt đầu kéo khi có dữ liệu trong dataTransfer.
          event.dataTransfer.setData('text/plain', lesson.lessonId);
          setDraggedIndex(index);
        }}
        onDragOver={(event) => {
          if (draggedIndex !== null) {
            event.preventDefault();
          }
        }}
        onDrop={(event) => {
          event.preventDefault();
          if (draggedIndex !== null) {
            void move(draggedIndex, index);
          }
          setDraggedIndex(null);
        }}
        onDragEnd={() => {
          setDraggedIndex(null);
        }}
        className="flex flex-wrap items-center gap-3 rounded-lg border border-border bg-card p-3"
      >
        <GripVertical aria-hidden className="size-5 shrink-0 cursor-grab text-text-muted" />
        <span className="w-6 shrink-0 text-sm text-text-muted">{lesson.lessonOrder}</span>
        {isEditingThis ? (
          <form
            noValidate
            aria-label={`Sửa Bài học ${lesson.lessonTitle}`}
            onSubmit={(event) => void saveEdit(event)}
            className="flex min-w-0 flex-1 flex-wrap items-end gap-3"
          >
            <FormField label="Tiêu đề bài học" isRequired error={editError}>
              {(control) => (
                <Input
                  {...control}
                  maxLength={LESSON_TITLE_MAX_LENGTH}
                  value={editing.title}
                  onChange={(event) => {
                    setEditing({ lessonId: lesson.lessonId, title: event.target.value });
                  }}
                />
              )}
            </FormField>
            <Button type="submit" isLoading={isSavingEdit}>
              Lưu
            </Button>
            <Button
              tone="secondary"
              disabled={isSavingEdit}
              onClick={() => {
                setEditing(null);
                setEditError(undefined);
              }}
            >
              Hủy
            </Button>
          </form>
        ) : (
          <>
            <span className="min-w-0 flex-1 text-base text-text">{lesson.lessonTitle}</span>
            {lesson.isPreview ? <Badge tone="primary">Xem thử</Badge> : null}
            <label className="flex items-center gap-2 text-sm text-text">
              <input
                type="checkbox"
                className="size-4"
                checked={lesson.isPreview}
                aria-label={`Bài học xem thử: ${lesson.lessonTitle}`}
                onChange={(event) => void togglePreview(lesson, event.target.checked)}
              />
              Cho xem thử
            </label>
            <div className="flex items-center gap-2">
              <Button
                tone="secondary"
                aria-label={`Chuyển lên: ${lesson.lessonTitle}`}
                disabled={index === 0 || isReordering}
                onClick={() => void move(index, index - 1)}
              >
                <ArrowUp aria-hidden className="size-4" />
              </Button>
              <Button
                tone="secondary"
                aria-label={`Chuyển xuống: ${lesson.lessonTitle}`}
                disabled={index === count - 1 || isReordering}
                onClick={() => void move(index, index + 1)}
              >
                <ArrowDown aria-hidden className="size-4" />
              </Button>
              <Button
                tone="secondary"
                aria-label={`Sửa Bài học ${lesson.lessonTitle}`}
                onClick={() => {
                  setEditError(undefined);
                  setEditing({ lessonId: lesson.lessonId, title: lesson.lessonTitle });
                }}
              >
                Sửa
              </Button>
              <Button
                tone="secondary"
                aria-label={`Xóa Bài học ${lesson.lessonTitle}`}
                onClick={() => {
                  setPendingDelete(lesson);
                }}
              >
                Xóa
              </Button>
            </div>
            <LessonVideo
              courseId={courseId}
              lessonId={lesson.lessonId}
              lessonTitle={lesson.lessonTitle}
              initialStatus={lesson.videoProcessingStatus}
            />
          </>
        )}
      </li>
    );
  };

  const renderBody = () => {
    if (state.kind === 'Loading') {
      return (
        <DelayedSkeleton>
          <div className="flex flex-col gap-2">
            <Skeleton className="h-10" />
            <Skeleton className="h-10" />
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
            <Button tone="secondary" onClick={reload}>
              Thử lại
            </Button>
            <Button tone="secondary" onClick={() => void navigate('/courses')}>
              Quay lại
            </Button>
          </div>
        </div>
      );
    }
    return (
      <div className="flex max-w-3xl flex-col gap-4">
        <form
          ref={addFormRef}
          noValidate
          aria-label="Thêm Bài học"
          onSubmit={(event) => void addLesson(event)}
          className="flex flex-wrap items-end gap-3"
        >
          <FormField label="Tiêu đề bài học" isRequired error={addError}>
            {(control) => (
              <Input
                {...control}
                className="w-80"
                maxLength={LESSON_TITLE_MAX_LENGTH}
                value={newTitle}
                onChange={(event) => {
                  setNewTitle(event.target.value);
                }}
              />
            )}
          </FormField>
          <Button type="submit" isLoading={isAdding}>
            Thêm Bài học
          </Button>
        </form>
        {state.lessons.length === 0 ? (
          <EmptyState
            kind="NoData"
            message="Chưa có Bài học"
            actionLabel="Thêm Bài học"
            onAction={focusAddInput}
          />
        ) : (
          <ul ref={listRef} aria-label="Danh sách Bài học" className="flex flex-col gap-2">
            {state.lessons.map((lesson, index) =>
              renderLesson(lesson, index, state.lessons.length),
            )}
          </ul>
        )}
      </div>
    );
  };

  return (
    <div className="flex flex-col gap-6">
      <div className="flex items-center justify-between gap-3">
        <h1 className="text-2xl font-semibold text-text">
          {state.kind === 'Success' ? `Bài học: ${state.courseTitle}` : 'Bài học'}
        </h1>
        <Button tone="secondary" onClick={() => void navigate('/courses')}>
          Quay lại
        </Button>
      </div>
      {renderBody()}
      <ConfirmDialog
        isOpen={pendingDelete !== null}
        onOpenChange={(isOpen) => {
          if (!isOpen) {
            setPendingDelete(null);
          }
        }}
        title="Xóa Bài học này?"
        description={`Bài học "${pendingDelete?.lessonTitle ?? ''}" sẽ bị xóa khỏi khóa và Thứ tự bài học của các bài sau được dồn lại.`}
        confirmLabel="Xóa Bài học"
        isDangerous
        isSubmitting={isDeleting}
        onConfirm={() => void confirmDelete()}
      />
    </div>
  );
}
