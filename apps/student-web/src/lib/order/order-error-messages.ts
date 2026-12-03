import { GENERIC_ERROR_MESSAGE } from '../cart/cart-error-messages';

export const RATE_LIMITED_MESSAGE = 'Bạn thao tác hơi nhanh. Vui lòng thử lại sau ít phút.';

const MESSAGES: Readonly<Record<string, string>> = {
  CART_EMPTY: 'Giỏ hàng của bạn đang trống.',
  COURSE_ALREADY_OWNED: 'Bạn đã sở hữu một khóa trong giỏ. Hãy xóa khóa đó rồi thử lại.',
  COURSE_IN_ACTIVE_ORDER: 'Một khóa trong giỏ đang nằm trong Đơn chưa xử lý xong của bạn.',
  COURSE_NOT_AVAILABLE: 'Một khóa trong giỏ không còn được bán. Hãy xóa khóa đó rồi thử lại.',
  COUPON_EXPIRED: 'Coupon đã hết hạn. Bạn bỏ Coupon rồi thử lại nhé.',
  COUPON_NOT_APPLICABLE: 'Coupon không áp dụng cho khóa trong giỏ. Bạn bỏ Coupon rồi thử lại nhé.',
  COUPON_NOT_FOUND: 'Không tìm thấy Coupon này. Bạn bỏ Coupon rồi thử lại nhé.',
};

/** Câu tiếng Việt khi Checkout lỗi: 429 có câu riêng, mã chưa biết dùng câu chung, không lộ mã (conventions mục 4). */
export function getCheckoutErrorMessage(status: number | undefined, errorCode?: string): string {
  if (status === 429) {
    return RATE_LIMITED_MESSAGE;
  }
  return (errorCode === undefined ? undefined : MESSAGES[errorCode]) ?? GENERIC_ERROR_MESSAGE;
}
