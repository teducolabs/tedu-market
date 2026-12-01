'use server';

import {
  deleteApiV1CartCoupon,
  deleteApiV1CartItemsByCourseId,
  postApiV1CartItems,
  putApiV1CartCoupon,
} from '@tedu-market/api-client';
import type { CartDto } from '@tedu-market/api-client';
import { revalidatePath } from 'next/cache';
import { getAuthorizedRequestOptions } from '../session/authorized-request';
import {
  getCartErrorMessage,
  GENERIC_ERROR_MESSAGE,
  readProblemDetails,
} from './cart-error-messages';

export type CartActionResult =
  | { isSuccess: true; cart: CartDto }
  | {
      isSuccess: false;
      message: string;
      /** Chưa đăng nhập (hoặc phiên hết hạn): UI đưa sang Đăng nhập bằng Google. */
      isSignInRequired: boolean;
      /** Khóa đã có Enrollment: UI kèm link Vào học. */
      isCourseOwned: boolean;
    };

interface ApiResult {
  data?: CartDto | undefined;
  error?: unknown;
  response?: Response | undefined;
}

function toActionResult(result: ApiResult): CartActionResult {
  if (result.data !== undefined) {
    // Giỏ hàng đổi thì header (số khóa), Chi tiết khóa học và trang Giỏ hàng phải đọc lại.
    revalidatePath('/', 'layout');
    return { isSuccess: true, cart: result.data };
  }
  const status = result.response?.status;
  const { errorCode } = readProblemDetails(result.error);
  const isForbidden = status === 403;
  return {
    isSuccess: false,
    message: isForbidden
      ? 'Tài khoản này không dùng được Giỏ hàng.'
      : status === 400
        ? getCartErrorMessage(errorCode)
        : GENERIC_ERROR_MESSAGE,
    isSignInRequired: status === 401,
    isCourseOwned: errorCode === 'COURSE_ALREADY_OWNED',
  };
}

const SIGN_IN_REQUIRED: CartActionResult = {
  isSuccess: false,
  message: 'Bạn cần đăng nhập để dùng Giỏ hàng.',
  isSignInRequired: true,
  isCourseOwned: false,
};

/** Thêm khóa vào Giỏ hàng (FR-06); khóa đã mua bị API từ chối (FR-30). */
export async function addCourseToCart(courseId: string): Promise<CartActionResult> {
  const options = await getAuthorizedRequestOptions();
  if (options === null) {
    return SIGN_IN_REQUIRED;
  }
  return toActionResult(await postApiV1CartItems({ ...options, body: { courseId } }));
}

/** Xóa một khóa khỏi Giỏ hàng, Giá cuối tính lại ở API (FR-29). */
export async function removeCourseFromCart(courseId: string): Promise<CartActionResult> {
  const options = await getAuthorizedRequestOptions();
  if (options === null) {
    return SIGN_IN_REQUIRED;
  }
  return toActionResult(await deleteApiV1CartItemsByCourseId({ ...options, path: { courseId } }));
}

/** Áp Mã Coupon vào Giỏ hàng (FR-07); Coupon hết hạn hoặc không áp dụng thì giỏ giữ nguyên. */
export async function applyCartCoupon(code: string): Promise<CartActionResult> {
  const options = await getAuthorizedRequestOptions();
  if (options === null) {
    return SIGN_IN_REQUIRED;
  }
  return toActionResult(await putApiV1CartCoupon({ ...options, body: { code } }));
}

/** Bỏ Coupon khỏi Giỏ hàng. */
export async function removeCartCoupon(): Promise<CartActionResult> {
  const options = await getAuthorizedRequestOptions();
  if (options === null) {
    return SIGN_IN_REQUIRED;
  }
  return toActionResult(await deleteApiV1CartCoupon(options));
}
