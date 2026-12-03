'use server';

import {
  getApiV1MyCourses,
  getApiV1OrdersByOrderId,
  postApiV1Orders,
} from '@tedu-market/api-client';
import { revalidatePath } from 'next/cache';
import { readProblemDetails } from '../cart/cart-error-messages';
import { getAuthorizedRequestOptions } from '../session/authorized-request';
import { getCheckoutErrorMessage } from './order-error-messages';

export type CheckoutResult =
  | { isSuccess: true; orderId: string }
  | { isSuccess: false; message: string; isSignInRequired: boolean };

/** Request thua cuộc song song cùng khóa nhận 409; gọi lại cùng khóa sẽ nhận Đơn đã tạo (decision log T45). */
const MAX_CHECKOUT_ATTEMPTS = 2;

/** Checkout: chuyển Giỏ hàng thành Đơn Mới; cùng `idempotencyKey` chỉ tạo đúng 1 Đơn (FR-08, FR-09). */
export async function checkoutCart(idempotencyKey: string): Promise<CheckoutResult> {
  const options = await getAuthorizedRequestOptions();
  if (options === null) {
    return { isSuccess: false, message: 'Bạn cần đăng nhập để Checkout.', isSignInRequired: true };
  }
  let result = await postApiV1Orders({
    ...options,
    headers: { ...options.headers, 'Idempotency-Key': idempotencyKey },
  });
  for (
    let attempt = 1;
    attempt < MAX_CHECKOUT_ATTEMPTS && result.response?.status === 409;
    attempt += 1
  ) {
    result = await postApiV1Orders({
      ...options,
      headers: { ...options.headers, 'Idempotency-Key': idempotencyKey },
    });
  }
  if (result.data !== undefined) {
    // Giỏ đã được làm trống: header (số khóa) và trang Giỏ hàng phải đọc lại.
    revalidatePath('/', 'layout');
    return { isSuccess: true, orderId: result.data.orderId };
  }
  const status = result.response?.status;
  return {
    isSuccess: false,
    message: getCheckoutErrorMessage(status, readProblemDetails(result.error).errorCode),
    isSignInRequired: status === 401,
  };
}

export type OrderStatusResult = { isSuccess: true; status: string } | { isSuccess: false };

/** Hỏi trạng thái hiện tại của Đơn cho polling ở màn hình Thanh toán (FR-11). */
export async function getOrderStatus(orderId: string): Promise<OrderStatusResult> {
  const options = await getAuthorizedRequestOptions();
  if (options === null) {
    return { isSuccess: false };
  }
  const result = await getApiV1OrdersByOrderId({ ...options, path: { orderId } });
  return result.data === undefined
    ? { isSuccess: false }
    : { isSuccess: true, status: result.data.status };
}

/** Mọi khóa của Đơn đã có Enrollment chưa (Enrollment tạo bất đồng bộ sau Đã thanh toán, NFR-02). */
export async function areCoursesEnrolled(courseIds: readonly string[]): Promise<boolean> {
  const options = await getAuthorizedRequestOptions();
  if (options === null) {
    return false;
  }
  const result = await getApiV1MyCourses(options);
  if (result.data === undefined) {
    return false;
  }
  const enrolled = new Set(result.data.map((course) => course.courseId));
  return courseIds.every((courseId) => enrolled.has(courseId));
}
