import { getApiV1Cart } from '@tedu-market/api-client';
import type { CartDto } from '@tedu-market/api-client';
import { getAuthorizedRequestOptions } from '../session/authorized-request';

/** Lỗi tải Giỏ hàng; thông điệp không chứa chi tiết nội bộ (để `error.tsx` hiện câu chung). */
export class CartLoadError extends Error {
  constructor() {
    super('Cart could not be loaded');
    this.name = 'CartLoadError';
  }
}

/**
 * Tải Giỏ hàng của Học viên đang đăng nhập (FR-06). Trả `null` với Khách hoặc tài khoản không có Giỏ hàng (401/403);
 * lỗi khác ném `CartLoadError`.
 */
export async function fetchCart(): Promise<CartDto | null> {
  const options = await getAuthorizedRequestOptions();
  if (options === null) {
    return null;
  }
  const result = await getApiV1Cart(options);
  const status = result.response?.status;
  if (status === 401 || status === 403) {
    return null;
  }
  if (result.data === undefined) {
    throw new CartLoadError();
  }
  return result.data;
}

/** Số khóa trên header; lỗi tải không được làm hỏng mọi trang nên coi như 0. */
export async function fetchCartCount(): Promise<number> {
  try {
    return (await fetchCart())?.items.length ?? 0;
  } catch (error) {
    if (error instanceof CartLoadError) {
      return 0;
    }
    throw error;
  }
}
