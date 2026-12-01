import {
  Banner,
  Button,
  ConfirmDialog,
  DelayedSkeleton,
  EmptyState,
  FormField,
  Input,
  Skeleton,
  StatusBadge,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
  showErrorToast,
  showSuccessToast,
} from '@tedu-market/ui';
import { useCallback, useEffect, useRef, useState, type SyntheticEvent } from 'react';
import { useNavigate, useOutletContext } from 'react-router';
import { CouponCoursePicker } from '../components/coupon-course-picker';
import { formatDateTime } from '../lib/courses/course-format';
import {
  createCoupon,
  deleteCoupon,
  listCoupons,
  updateCoupon,
  type CouponCourse,
  type CouponFieldErrors,
  type CouponItem,
} from '../lib/coupons/coupon-api';
import {
  formatDiscountPercent,
  isCouponExpired,
  toDateTimeLocalValue,
  toExpiresAtIso,
} from '../lib/coupons/coupon-format';
import type { AdminAppRole } from '../lib/sidebar-items';

const LOAD_ERROR_MESSAGE = 'Có sự cố khi tải danh sách. Bạn thử lại sau ít phút.';
const DELETE_ERROR_MESSAGE = 'Không thể xóa Coupon. Bạn thử lại sau ít phút.';
export const REQUIRED_CODE_MESSAGE = 'Bạn cần nhập Mã Coupon';
export const INVALID_DISCOUNT_PERCENT_MESSAGE = 'Phần trăm giảm từ 1 đến 100';
export const REQUIRED_EXPIRES_AT_MESSAGE = 'Bạn cần chọn Hạn dùng';
export const REQUIRED_COURSES_MESSAGE = 'Chọn ít nhất 1 Khóa học';

type ListState = { kind: 'Loading' } | { kind: 'Error' } | { kind: 'Success'; items: CouponItem[] };

/** `null` là đóng form; `coupon` là `null` khi tạo mới, có giá trị khi sửa. */
type FormState = { coupon: CouponItem | null } | null;

function readText(data: FormData, name: string): string {
  const value = data.get(name);
  return typeof value === 'string' ? value : '';
}

function describeScope(coupon: CouponItem): string {
  if (coupon.appliesToAllCourses) {
    return 'Mọi khóa học';
  }
  if (coupon.courses.length === 0) {
    return 'Không còn khóa nào';
  }
  return coupon.courses.map((course) => course.title).join(', ');
}

/** Màn hình Coupon của Admin (FR-31): bảng, form tạo/sửa, modal xác nhận xóa. */
export function CouponsPage() {
  const navigate = useNavigate();
  const { role } = useOutletContext<{ role: AdminAppRole }>();
  const formRef = useRef<HTMLFormElement>(null);
  const [reloadCount, setReloadCount] = useState(0);
  const [state, setState] = useState<ListState>({ kind: 'Loading' });
  const [form, setForm] = useState<FormState>(null);
  const [fieldErrors, setFieldErrors] = useState<CouponFieldErrors>({});
  const [isForAllCourses, setIsForAllCourses] = useState(true);
  const [selectedCourses, setSelectedCourses] = useState<CouponCourse[]>([]);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [pendingDelete, setPendingDelete] = useState<CouponItem | null>(null);
  const [isDeleting, setIsDeleting] = useState(false);

  useEffect(() => {
    if (role !== 'Admin') {
      return;
    }
    let isCancelled = false;
    setState({ kind: 'Loading' });
    void listCoupons().then((result) => {
      if (!isCancelled) {
        setState(result.isSuccess ? { kind: 'Success', items: result.value } : { kind: 'Error' });
      }
    });
    return () => {
      isCancelled = true;
    };
  }, [role, reloadCount]);

  const reload = useCallback(() => {
    setReloadCount((count) => count + 1);
  }, []);

  if (role !== 'Admin') {
    return (
      <EmptyState
        kind="NoPermission"
        message="Bạn không có quyền vào mục này."
        actionLabel="Quay lại"
        onAction={() => void navigate(-1)}
      />
    );
  }

  const openForm = (coupon: CouponItem | null) => {
    setFieldErrors({});
    setIsForAllCourses(coupon?.appliesToAllCourses ?? true);
    setSelectedCourses(coupon?.courses ?? []);
    setForm({ coupon });
  };

  const focusInvalidField = () => {
    formRef.current?.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus();
  };

  const handleSubmit = async (event: SyntheticEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (form === null) {
      return;
    }
    const data = new FormData(event.currentTarget);
    const code = readText(data, 'code').trim();
    const percentText = readText(data, 'discountPercent').trim();
    const discountPercent = /^\d+$/.test(percentText) ? Number(percentText) : 0;
    const expiresAt = toExpiresAtIso(readText(data, 'expiresAt'));
    const errors: CouponFieldErrors = {
      ...(code === '' ? { code: REQUIRED_CODE_MESSAGE } : {}),
      ...(discountPercent < 1 || discountPercent > 100
        ? { discountPercent: INVALID_DISCOUNT_PERCENT_MESSAGE }
        : {}),
      ...(expiresAt === null ? { expiresAt: REQUIRED_EXPIRES_AT_MESSAGE } : {}),
      ...(!isForAllCourses && selectedCourses.length === 0
        ? { courseIds: REQUIRED_COURSES_MESSAGE }
        : {}),
    };
    setFieldErrors(errors);
    if (expiresAt === null || Object.keys(errors).length > 0) {
      queueMicrotask(focusInvalidField);
      return;
    }
    const input = {
      code,
      discountPercent,
      expiresAt,
      appliesToAllCourses: isForAllCourses,
      courseIds: isForAllCourses ? [] : selectedCourses.map((course) => course.courseId),
    };
    setIsSubmitting(true);
    const result =
      form.coupon === null
        ? await createCoupon(input)
        : await updateCoupon(form.coupon.couponId, input);
    setIsSubmitting(false);
    if (result.isSuccess) {
      showSuccessToast('Đã lưu');
      setForm(null);
      reload();
      return;
    }
    setFieldErrors(result.fieldErrors);
    if (result.message !== null) {
      showErrorToast(result.message);
    }
    queueMicrotask(focusInvalidField);
  };

  const confirmDelete = async () => {
    if (pendingDelete === null) {
      return;
    }
    setIsDeleting(true);
    const result = await deleteCoupon(pendingDelete.couponId);
    setIsDeleting(false);
    if (result.isSuccess) {
      showSuccessToast('Đã xóa Coupon');
      reload();
    } else {
      showErrorToast(DELETE_ERROR_MESSAGE);
    }
    setPendingDelete(null);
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
          <div>
            <Button tone="secondary" onClick={reload}>
              Thử lại
            </Button>
          </div>
        </div>
      );
    }
    if (state.items.length === 0) {
      return (
        <EmptyState
          kind="NoData"
          message="Chưa có Coupon nào."
          actionLabel="Tạo Coupon"
          onAction={() => {
            openForm(null);
          }}
        />
      );
    }
    const now = new Date();
    return (
      <Table>
        <TableHeader>
          <TableRow>
            <TableHead>Mã Coupon</TableHead>
            <TableHead>Phần trăm giảm</TableHead>
            <TableHead>Hạn dùng</TableHead>
            <TableHead>Khóa học áp dụng</TableHead>
            <TableHead>
              <span className="sr-only">Thao tác</span>
            </TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {state.items.map((coupon) => (
            <TableRow key={coupon.couponId}>
              <TableCell>{coupon.code}</TableCell>
              <TableCell>{formatDiscountPercent(coupon.discountPercent)}</TableCell>
              <TableCell>
                <div className="flex flex-wrap items-center gap-2">
                  {formatDateTime(coupon.expiresAt)}
                  {isCouponExpired(coupon.expiresAt, now) ? <StatusBadge status="Expired" /> : null}
                </div>
              </TableCell>
              <TableCell>{describeScope(coupon)}</TableCell>
              <TableCell>
                <div className="flex justify-end gap-2">
                  <Button
                    tone="secondary"
                    aria-label={`Sửa Coupon ${coupon.code}`}
                    onClick={() => {
                      openForm(coupon);
                    }}
                  >
                    Sửa
                  </Button>
                  <Button
                    tone="danger"
                    aria-label={`Xóa Coupon ${coupon.code}`}
                    onClick={() => {
                      setPendingDelete(coupon);
                    }}
                  >
                    Xóa
                  </Button>
                </div>
              </TableCell>
            </TableRow>
          ))}
        </TableBody>
      </Table>
    );
  };

  return (
    <div className="flex flex-col gap-6">
      <div className="flex items-center justify-between">
        <h1 className="text-2xl font-semibold text-text">Coupon</h1>
        {form === null ? (
          <Button
            onClick={() => {
              openForm(null);
            }}
          >
            Tạo Coupon
          </Button>
        ) : null}
      </div>
      {form === null ? null : (
        <form
          key={form.coupon?.couponId ?? 'new'}
          ref={formRef}
          noValidate
          aria-label={form.coupon === null ? 'Tạo Coupon' : 'Sửa Coupon'}
          onSubmit={(event) => {
            void handleSubmit(event);
          }}
          className="flex max-w-xl flex-col gap-4 rounded-lg border border-border bg-card p-4"
        >
          <FormField
            label="Mã Coupon"
            isRequired
            error={fieldErrors.code}
            hint="3-32 ký tự chữ, số, gạch ngang hoặc gạch dưới; không phân biệt hoa thường."
          >
            {(control) => (
              <Input
                {...control}
                name="code"
                maxLength={32}
                defaultValue={form.coupon?.code ?? ''}
              />
            )}
          </FormField>
          <FormField label="Phần trăm giảm (%)" isRequired error={fieldErrors.discountPercent}>
            {(control) => (
              <Input
                {...control}
                name="discountPercent"
                inputMode="numeric"
                maxLength={3}
                defaultValue={form.coupon?.discountPercent.toString() ?? ''}
              />
            )}
          </FormField>
          <FormField label="Hạn dùng" isRequired error={fieldErrors.expiresAt} hint="Giờ GMT+7.">
            {(control) => (
              <Input
                {...control}
                name="expiresAt"
                type="datetime-local"
                defaultValue={
                  form.coupon === null ? '' : toDateTimeLocalValue(form.coupon.expiresAt)
                }
              />
            )}
          </FormField>
          <fieldset className="flex flex-col gap-2">
            <legend className="text-sm font-medium text-text">
              Khóa học áp dụng
              <span className="font-normal text-text-muted"> (bắt buộc)</span>
            </legend>
            <label className="flex items-center gap-2 text-sm text-text">
              <input
                type="radio"
                name="scope"
                checked={isForAllCourses}
                onChange={() => {
                  setIsForAllCourses(true);
                }}
              />
              Mọi khóa học
            </label>
            <label className="flex items-center gap-2 text-sm text-text">
              <input
                type="radio"
                name="scope"
                checked={!isForAllCourses}
                onChange={() => {
                  setIsForAllCourses(false);
                }}
              />
              Một số khóa học
            </label>
            {isForAllCourses ? null : (
              <CouponCoursePicker
                selectedCourses={selectedCourses}
                onChange={setSelectedCourses}
                error={fieldErrors.courseIds}
              />
            )}
          </fieldset>
          <div className="flex gap-3">
            <Button type="submit" isLoading={isSubmitting}>
              Lưu
            </Button>
            <Button
              tone="secondary"
              disabled={isSubmitting}
              onClick={() => {
                setForm(null);
              }}
            >
              Quay lại
            </Button>
          </div>
        </form>
      )}
      {renderBody()}
      <ConfirmDialog
        isOpen={pendingDelete !== null}
        onOpenChange={(isOpen) => {
          if (!isOpen) {
            setPendingDelete(null);
          }
        }}
        title="Xóa Coupon này?"
        description={`Coupon "${pendingDelete?.code ?? ''}" sẽ biến mất khỏi danh sách và Học viên không dùng được nữa.`}
        confirmLabel="Xóa Coupon"
        isDangerous
        isSubmitting={isDeleting}
        onConfirm={() => {
          void confirmDelete();
        }}
      />
    </div>
  );
}
