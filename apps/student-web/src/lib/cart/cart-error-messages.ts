export const GENERIC_ERROR_MESSAGE = 'Có sự cố xảy ra. Bạn thử lại sau ít phút.';

const MESSAGES: Readonly<Record<string, string>> = {
  COURSE_ALREADY_OWNED: 'Bạn đã sở hữu khóa này.',
  COUPON_EXPIRED: 'Coupon đã hết hạn. Bạn thử Coupon khác nhé.',
  COUPON_NOT_APPLICABLE: 'Coupon không áp dụng cho khóa trong giỏ.',
  COUPON_NOT_FOUND: 'Không tìm thấy Coupon này. Bạn kiểm tra lại mã nhé.',
};

/** Câu tiếng Việt cho `errorCode` của Giỏ hàng; mã chưa biết thì dùng câu chung, không lộ mã (conventions mục 4). */
export function getCartErrorMessage(errorCode: string | undefined): string {
  return (errorCode === undefined ? undefined : MESSAGES[errorCode]) ?? GENERIC_ERROR_MESSAGE;
}

export interface ProblemDetails {
  errorCode?: string;
  errors?: Record<string, string[]>;
}

/** Đọc phần cần dùng của ProblemDetails (conventions mục 4); body lạ thì trả object rỗng. */
export function readProblemDetails(error: unknown): ProblemDetails {
  if (typeof error !== 'object' || error === null) {
    return {};
  }
  const { errorCode, errors } = error as { errorCode?: unknown; errors?: unknown };
  return {
    ...(typeof errorCode === 'string' ? { errorCode } : {}),
    ...(typeof errors === 'object' && errors !== null
      ? { errors: errors as Record<string, string[]> }
      : {}),
  };
}
