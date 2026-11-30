import {
  Banner,
  Button,
  ConfirmDialog,
  DelayedSkeleton,
  FormField,
  Input,
  Select,
  Skeleton,
  Textarea,
  showErrorToast,
  showSuccessToast,
} from '@tedu-market/ui';
import { useEffect, useRef, useState, type ChangeEvent, type SyntheticEvent } from 'react';
import { useBlocker, useNavigate, useOutletContext, useParams } from 'react-router';
import { CourseSubmissionPanel } from '../components/course-submission-panel';
import { listCategories, type CategoryItem } from '../lib/categories/category-api';
import {
  createCourse,
  getCourse,
  listInstructorOptions,
  updateCourse,
  uploadThumbnail,
  validateThumbnailFile,
  type CourseFieldErrors,
  type CourseItem,
  type InstructorOption,
} from '../lib/courses/course-api';
import { groupPriceDigits, toPriceDigits } from '../lib/courses/course-format';
import type { AdminAppRole } from '../lib/sidebar-items';

const LOAD_ERROR_MESSAGE = 'Có sự cố khi tải dữ liệu. Bạn thử lại sau ít phút.';
const TITLE_MAX_LENGTH = 200;
const DESCRIPTION_MAX_LENGTH = 5000;

export const REQUIRED_MESSAGES = {
  instructorProfileId: 'Bạn cần chọn Instructor',
  categoryId: 'Bạn cần chọn Category',
  title: 'Bạn cần nhập Tiêu đề khóa học',
  price: 'Bạn cần nhập Giá',
} as const;

const PUBLISHED_EDIT_MESSAGE: Record<AdminAppRole, string> = {
  Instructor:
    'Khóa sẽ ẩn với Khách cho đến khi Admin duyệt; Học viên đã mua vẫn học bản đã duyệt gần nhất.',
  Admin: 'Thay đổi áp dụng ngay cho Khách và Học viên, không cần duyệt lại vì bạn là Admin.',
};

type LoadState =
  | { kind: 'Loading' }
  | { kind: 'Error' }
  | {
      kind: 'Success';
      categories: CategoryItem[];
      instructors: InstructorOption[];
      course: CourseItem | null;
    };

interface FormValues {
  instructorProfileId: string;
  categoryId: string;
  title: string;
  description: string;
  priceDigits: string;
}

const emptyValues: FormValues = {
  instructorProfileId: '',
  categoryId: '',
  title: '',
  description: '',
  priceDigits: '',
};

/** Form tạo/sửa Khóa học (FR-19, FR-22, FR-23): `/courses/new` và `/courses/:courseId`. */
export function CourseFormPage() {
  const navigate = useNavigate();
  const { role } = useOutletContext<{ role: AdminAppRole }>();
  const { courseId } = useParams();
  const formRef = useRef<HTMLFormElement>(null);
  const [reloadCount, setReloadCount] = useState(0);
  const [state, setState] = useState<LoadState>({ kind: 'Loading' });
  const [values, setValues] = useState<FormValues>(emptyValues);
  const [thumbnail, setThumbnail] = useState<File | null>(null);
  const [errors, setErrors] = useState<CourseFieldErrors & { thumbnail?: string }>({});
  const [isDirty, setIsDirty] = useState(false);
  // Đồng bộ với `isDirty` nhưng đổi ngay lập tức, để điều hướng sau khi lưu xong không bị chặn.
  const isDirtyRef = useRef(false);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [isConfirmingPublishedEdit, setIsConfirmingPublishedEdit] = useState(false);

  const markDirty = (value: boolean) => {
    isDirtyRef.current = value;
    setIsDirty(value);
  };
  const blocker = useBlocker(() => isDirtyRef.current);

  const isEditing = courseId !== undefined;
  const isAdmin = role === 'Admin';

  useEffect(() => {
    let isCancelled = false;
    setState({ kind: 'Loading' });
    void Promise.all([
      listCategories(),
      isAdmin && !isEditing ? listInstructorOptions() : Promise.resolve(null),
      isEditing ? getCourse(courseId) : Promise.resolve(null),
    ]).then(([categories, instructors, course]) => {
      if (isCancelled) {
        return;
      }
      if (
        !categories.isSuccess ||
        instructors?.isSuccess === false ||
        course?.isSuccess === false
      ) {
        setState({ kind: 'Error' });
        return;
      }
      const loaded = course?.value ?? null;
      setValues(
        loaded === null
          ? emptyValues
          : {
              instructorProfileId: loaded.instructorProfileId,
              categoryId: loaded.categoryId,
              title: loaded.title,
              description: loaded.description,
              priceDigits: String(loaded.price),
            },
      );
      markDirty(false);
      setState({
        kind: 'Success',
        categories: categories.value,
        instructors: instructors?.value ?? [],
        course: loaded,
      });
    });
    return () => {
      isCancelled = true;
    };
  }, [courseId, isAdmin, isEditing, reloadCount]);

  useEffect(() => {
    if (!isDirty) {
      return;
    }
    const warnBeforeLeaving = (event: BeforeUnloadEvent) => {
      event.preventDefault();
    };
    window.addEventListener('beforeunload', warnBeforeLeaving);
    return () => {
      window.removeEventListener('beforeunload', warnBeforeLeaving);
    };
  }, [isDirty]);

  const change = (patch: Partial<FormValues>) => {
    setValues((current) => ({ ...current, ...patch }));
    markDirty(true);
  };

  const pickThumbnail = (event: ChangeEvent<HTMLInputElement>) => {
    const file = event.target.files?.[0] ?? null;
    if (file === null) {
      setThumbnail(null);
      setErrors((current) => ({ ...current, thumbnail: undefined }));
      return;
    }
    const message = validateThumbnailFile(file);
    if (message !== null) {
      event.target.value = '';
      setThumbnail(null);
      setErrors((current) => ({ ...current, thumbnail: message }));
      return;
    }
    setThumbnail(file);
    setErrors((current) => ({ ...current, thumbnail: undefined }));
    markDirty(true);
  };

  const focusFirstInvalid = () => {
    formRef.current?.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus();
  };

  /** Kiểm tra từng ô khi rời ô (ux.md mục 5); lỗi từ server của ô đó được thay bằng kết quả mới. */
  const validateOnBlur = (field: keyof typeof REQUIRED_MESSAGES) => {
    const message = validate()[field];
    setErrors((current) => ({ ...current, [field]: message }));
  };

  const validate = (): CourseFieldErrors => {
    const found: CourseFieldErrors = {};
    if (isAdmin && !isEditing && values.instructorProfileId === '') {
      found.instructorProfileId = REQUIRED_MESSAGES.instructorProfileId;
    }
    if (values.title.trim() === '') {
      found.title = REQUIRED_MESSAGES.title;
    }
    if (values.categoryId === '') {
      found.categoryId = REQUIRED_MESSAGES.categoryId;
    }
    if (values.priceDigits === '') {
      found.price = REQUIRED_MESSAGES.price;
    }
    return found;
  };

  const save = async () => {
    const input = {
      categoryId: values.categoryId,
      title: values.title,
      description: values.description,
      price: Number(values.priceDigits),
    };
    setIsSubmitting(true);
    const saved = isEditing
      ? await updateCourse(courseId, input)
      : await createCourse(input, isAdmin ? values.instructorProfileId : null);
    if (!saved.isSuccess) {
      setIsSubmitting(false);
      setErrors({ ...saved.fieldErrors });
      if (saved.message !== null) {
        showErrorToast(saved.message);
      }
      queueMicrotask(focusFirstInvalid);
      return;
    }
    const uploaded =
      thumbnail === null ? null : await uploadThumbnail(saved.course.courseId, thumbnail);
    setIsSubmitting(false);
    markDirty(false);
    if (uploaded?.isSuccess === false) {
      showErrorToast(`Đã lưu Khóa học nhưng chưa tải được ảnh. ${uploaded.message}`);
      void navigate(`/courses/${saved.course.courseId}`);
      return;
    }
    showSuccessToast('Đã lưu');
    void navigate('/courses');
  };

  const handleSubmit = (event: SyntheticEvent<HTMLFormElement>) => {
    event.preventDefault();
    const found = validate();
    if (Object.keys(found).length > 0) {
      setErrors({ ...found, thumbnail: errors.thumbnail });
      queueMicrotask(focusFirstInvalid);
      return;
    }
    setErrors({ thumbnail: errors.thumbnail });
    if (state.kind === 'Success' && state.course?.status === 'Published') {
      setIsConfirmingPublishedEdit(true);
      return;
    }
    void save();
  };

  const confirmPublishedEdit = () => {
    setIsConfirmingPublishedEdit(false);
    void save();
  };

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
            <Button tone="secondary" onClick={() => void navigate('/courses')}>
              Quay lại
            </Button>
          </div>
        </div>
      );
    }
    const { categories, instructors, course } = state;
    return (
      <form
        ref={formRef}
        noValidate
        aria-label={isEditing ? 'Sửa Khóa học' : 'Tạo Khóa học'}
        onSubmit={handleSubmit}
        className="flex max-w-2xl flex-col gap-6"
      >
        <fieldset className="flex flex-col gap-4 rounded-lg border border-border bg-card p-4">
          <legend className="px-1 text-lg font-semibold text-text">Thông tin</legend>
          {isAdmin && !isEditing ? (
            <FormField label="Instructor" isRequired error={errors.instructorProfileId}>
              {(control) => (
                <Select
                  {...control}
                  value={values.instructorProfileId}
                  onBlur={() => {
                    validateOnBlur('instructorProfileId');
                  }}
                  onChange={(event) => {
                    change({ instructorProfileId: event.target.value });
                  }}
                >
                  <option value="">Chọn Instructor</option>
                  {instructors.map((instructor) => (
                    <option
                      key={instructor.instructorProfileId}
                      value={instructor.instructorProfileId}
                    >
                      {instructor.label}
                    </option>
                  ))}
                </Select>
              )}
            </FormField>
          ) : null}
          <FormField label="Tiêu đề khóa học" isRequired error={errors.title}>
            {(control) => (
              <Input
                {...control}
                maxLength={TITLE_MAX_LENGTH}
                value={values.title}
                onBlur={() => {
                  validateOnBlur('title');
                }}
                onChange={(event) => {
                  change({ title: event.target.value });
                }}
              />
            )}
          </FormField>
          <FormField label="Mô tả khóa học" error={errors.description}>
            {(control) => (
              <Textarea
                {...control}
                maxLength={DESCRIPTION_MAX_LENGTH}
                value={values.description}
                onChange={(event) => {
                  change({ description: event.target.value });
                }}
              />
            )}
          </FormField>
          <FormField label="Category" isRequired error={errors.categoryId}>
            {(control) => (
              <Select
                {...control}
                value={values.categoryId}
                onBlur={() => {
                  validateOnBlur('categoryId');
                }}
                onChange={(event) => {
                  change({ categoryId: event.target.value });
                }}
              >
                <option value="">Chọn Category</option>
                {categories.map((category) => (
                  <option key={category.categoryId} value={category.categoryId}>
                    {category.name}
                  </option>
                ))}
              </Select>
            )}
          </FormField>
        </fieldset>
        <fieldset className="flex flex-col gap-4 rounded-lg border border-border bg-card p-4">
          <legend className="px-1 text-lg font-semibold text-text">Giá</legend>
          <FormField label="Giá (₫)" isRequired error={errors.price}>
            {(control) => (
              <Input
                {...control}
                inputMode="numeric"
                autoComplete="off"
                value={groupPriceDigits(values.priceDigits)}
                onBlur={() => {
                  validateOnBlur('price');
                }}
                onChange={(event) => {
                  change({ priceDigits: toPriceDigits(event.target.value) });
                }}
              />
            )}
          </FormField>
        </fieldset>
        <fieldset className="flex flex-col gap-4 rounded-lg border border-border bg-card p-4">
          <legend className="px-1 text-lg font-semibold text-text">Thumbnail</legend>
          {course?.thumbnailUrl ? (
            // eslint-disable-next-line @next/next/no-img-element -- AdminApp dùng Vite, không có next/image
            <img
              src={course.thumbnailUrl}
              alt={course.title}
              className="aspect-video w-60 rounded-lg border border-border object-cover"
            />
          ) : null}
          <FormField
            label="Ảnh thumbnail"
            error={errors.thumbnail}
            hint="Ảnh JPEG, PNG hoặc WebP, tối đa 2 MB. Ảnh mới thay ảnh hiện tại khi bạn lưu."
          >
            {(control) => (
              <Input
                {...control}
                type="file"
                accept="image/jpeg,image/png,image/webp"
                onChange={pickThumbnail}
              />
            )}
          </FormField>
        </fieldset>
        <div className="sticky bottom-0 -mx-1 flex gap-3 border-t border-border bg-bg px-1 py-3">
          <Button type="submit" isLoading={isSubmitting}>
            Lưu
          </Button>
          <Button
            tone="secondary"
            disabled={isSubmitting}
            onClick={() => void navigate('/courses')}
          >
            Quay lại
          </Button>
        </div>
      </form>
    );
  };

  return (
    <div className="flex flex-col gap-6">
      <h1 className="text-2xl font-semibold text-text">
        {isEditing ? 'Sửa khóa học' : 'Tạo khóa học'}
      </h1>
      {state.kind === 'Success' && state.course !== null ? (
        <CourseSubmissionPanel
          course={state.course}
          role={role}
          isDirty={isDirty}
          onCourseChanged={(changed) => {
            setState({ ...state, course: changed });
          }}
          onStale={() => {
            setReloadCount((count) => count + 1);
          }}
        />
      ) : null}
      {renderBody()}
      <ConfirmDialog
        isOpen={blocker.state === 'blocked'}
        onOpenChange={(isOpen) => {
          if (!isOpen && blocker.state === 'blocked') {
            blocker.reset();
          }
        }}
        title="Rời trang mà chưa lưu?"
        description="Thay đổi bạn vừa nhập sẽ mất nếu rời trang."
        confirmLabel="Rời trang"
        isDangerous
        onConfirm={() => {
          if (blocker.state === 'blocked') {
            blocker.proceed();
          }
        }}
      />
      <ConfirmDialog
        isOpen={isConfirmingPublishedEdit}
        onOpenChange={setIsConfirmingPublishedEdit}
        title="Lưu thay đổi khóa đã đăng?"
        description={PUBLISHED_EDIT_MESSAGE[role]}
        confirmLabel="Lưu thay đổi"
        onConfirm={confirmPublishedEdit}
      />
    </div>
  );
}
