import {
  deleteApiV1CouponsByCouponId,
  getApiV1Coupons,
  postApiV1Coupons,
  putApiV1CouponsByCouponId,
} from '@tedu-market/api-client';

export interface CouponCourse {
  courseId: string;
  title: string;
}

export interface CouponItem {
  couponId: string;
  code: string;
  discountPercent: number;
  expiresAt: string;
  appliesToAllCourses: boolean;
  courses: CouponCourse[];
}

export interface CouponInput {
  code: string;
  discountPercent: number;
  expiresAt: string;
  appliesToAllCourses: boolean;
  courseIds: string[];
}

export interface CouponFieldErrors {
  code?: string;
  discountPercent?: string;
  expiresAt?: string;
  courseIds?: string;
}

export type LoadResult<T> = { isSuccess: true; value: T } | { isSuccess: false };
export type ActionResult = { isSuccess: true } | { isSuccess: false };
export type SaveCouponResult =
  | { isSuccess: true }
  | { isSuccess: false; fieldErrors: CouponFieldErrors; message: string | null };

const GENERIC_SAVE_ERROR = 'Có sự cố khi lưu Coupon. Bạn thử lại sau ít phút.';
const FIELD_NAMES = ['code', 'discountPercent', 'expiresAt', 'courseIds'] as const;

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null;
}

function toSaveResult(response: Response | undefined, error: unknown): SaveCouponResult {
  if (response?.ok === true) {
    return { isSuccess: true };
  }
  const errors = response?.status === 400 && isRecord(error) ? error.errors : null;
  const fieldErrors: CouponFieldErrors = {};
  if (isRecord(errors)) {
    for (const field of FIELD_NAMES) {
      const messages = errors[field];
      if (Array.isArray(messages) && typeof messages[0] === 'string') {
        fieldErrors[field] = messages[0];
      }
    }
  }
  return Object.keys(fieldErrors).length === 0
    ? { isSuccess: false, fieldErrors, message: GENERIC_SAVE_ERROR }
    : { isSuccess: false, fieldErrors, message: null };
}

/** Gọi `GET /api/v1/coupons` (Admin, FR-31): mọi Coupon, mới tạo trước. */
export async function listCoupons(): Promise<LoadResult<CouponItem[]>> {
  const { data, response } = await getApiV1Coupons();
  if (response?.ok !== true || data === undefined) {
    return { isSuccess: false };
  }
  return {
    isSuccess: true,
    value: data.map((coupon) => ({
      couponId: coupon.couponId,
      code: coupon.code,
      discountPercent: Number(coupon.discountPercent),
      expiresAt: coupon.expiresAt,
      appliesToAllCourses: coupon.appliesToAllCourses,
      courses: coupon.courses.map(({ courseId, title }) => ({ courseId, title })),
    })),
  };
}

/** Gọi `POST /api/v1/coupons` (Admin, FR-31); lỗi 400 theo trường gắn đúng ô (FR-26). */
export async function createCoupon(input: CouponInput): Promise<SaveCouponResult> {
  const { response, error } = await postApiV1Coupons({ body: input });
  return toSaveResult(response, error);
}

/** Gọi `PUT /api/v1/coupons/{couponId}` (Admin, FR-31). */
export async function updateCoupon(
  couponId: string,
  input: CouponInput,
): Promise<SaveCouponResult> {
  const { response, error } = await putApiV1CouponsByCouponId({ path: { couponId }, body: input });
  return toSaveResult(response, error);
}

/** Gọi `DELETE /api/v1/coupons/{couponId}` (Admin, FR-31). */
export async function deleteCoupon(couponId: string): Promise<ActionResult> {
  const { response } = await deleteApiV1CouponsByCouponId({ path: { couponId } });
  return { isSuccess: response?.ok === true };
}
