import { getApiV1OrdersByOrderId, getApiV1OrdersByOrderIdPayment } from '@tedu-market/api-client';
import type { OrderDto, OrderPaymentDto } from '@tedu-market/api-client';
import { readProblemDetails } from '../cart/cart-error-messages';
import { getAuthorizedRequestOptions } from '../session/authorized-request';

/** Lỗi tải màn hình Thanh toán; thông điệp không chứa chi tiết nội bộ (để `error.tsx` hiện câu chung). */
export class PaymentPageLoadError extends Error {
  constructor() {
    super('Payment page could not be loaded');
    this.name = 'PaymentPageLoadError';
  }
}

export type PaymentPageData =
  /** Khách, hoặc không có Đơn này của Học viên: UI chuyển về Đăng nhập / Giỏ hàng. */
  | { kind: 'SignInRequired' }
  | { kind: 'NoOrder' }
  /** Vượt giới hạn 429 khi lấy Mã QR. */
  | { kind: 'RateLimited' }
  | { kind: 'Loaded'; order: OrderDto; payment: OrderPaymentDto | null };

/**
 * Tải dữ liệu màn hình Thanh toán (FR-10, FR-11): Đơn và, nếu Đơn còn Mới và còn hạn, thông tin Mã QR.
 * Đơn Mới nhưng API báo không thanh toán được (quá hạn, job Hết hạn chưa quét) được coi là Hết hạn.
 */
export async function fetchPaymentPage(orderId: string): Promise<PaymentPageData> {
  const options = await getAuthorizedRequestOptions();
  if (options === null) {
    return { kind: 'SignInRequired' };
  }
  const orderResult = await getApiV1OrdersByOrderId({ ...options, path: { orderId } });
  const orderStatus = orderResult.response?.status;
  if (orderStatus === 401) {
    return { kind: 'SignInRequired' };
  }
  if (orderStatus === 404 || orderStatus === 403) {
    return { kind: 'NoOrder' };
  }
  if (orderResult.data === undefined) {
    throw new PaymentPageLoadError();
  }
  const order = orderResult.data;
  if (order.status !== 'New') {
    return { kind: 'Loaded', order, payment: null };
  }
  const paymentResult = await getApiV1OrdersByOrderIdPayment({ ...options, path: { orderId } });
  if (paymentResult.data !== undefined) {
    return { kind: 'Loaded', order, payment: paymentResult.data };
  }
  const paymentStatus = paymentResult.response?.status;
  if (paymentStatus === 429) {
    return { kind: 'RateLimited' };
  }
  if (
    paymentStatus === 400 &&
    readProblemDetails(paymentResult.error).errorCode === 'ORDER_NOT_PAYABLE'
  ) {
    return { kind: 'Loaded', order: { ...order, status: 'Expired' }, payment: null };
  }
  throw new PaymentPageLoadError();
}
