import { getApiV1Orders } from '@tedu-market/api-client';
import type { OrderHistoryDto } from '@tedu-market/api-client';
import { getAuthorizedRequestOptions } from '../session/authorized-request';

export const ORDER_HISTORY_PAGE_SIZE = 20;

export interface OrderHistoryData {
  orders: OrderHistoryDto[];
  totalCount: number;
  pageNumber: number;
}

/** Lỗi tải Lịch sử đơn; thông điệp không chứa chi tiết nội bộ (để `error.tsx` hiện câu chung). */
export class OrderHistoryLoadError extends Error {
  constructor() {
    super('Order history could not be loaded');
    this.name = 'OrderHistoryLoadError';
  }
}

/** Đọc `?page=` của `/orders`; giá trị sai về trang 1. */
export function parseOrderHistoryPage(value: string | string[] | undefined): number {
  const parsed = Number.parseInt(Array.isArray(value) ? (value[0] ?? '') : (value ?? ''), 10);
  return Number.isSafeInteger(parsed) && parsed >= 1 ? parsed : 1;
}

/**
 * Tải Lịch sử đơn của Học viên đang đăng nhập (FR-37), mới nhất trước, phân trang.
 * Trả `null` với Khách (401/403); lỗi khác ném `OrderHistoryLoadError`.
 */
export async function fetchOrderHistory(pageNumber: number): Promise<OrderHistoryData | null> {
  const options = await getAuthorizedRequestOptions();
  if (options === null) {
    return null;
  }
  const result = await getApiV1Orders({
    ...options,
    query: { pageNumber, pageSize: ORDER_HISTORY_PAGE_SIZE },
  });
  const status = result.response?.status;
  if (status === 401 || status === 403) {
    return null;
  }
  if (result.data === undefined) {
    throw new OrderHistoryLoadError();
  }
  return {
    orders: result.data.items,
    totalCount: Number(result.data.totalCount),
    pageNumber,
  };
}
