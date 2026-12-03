import {
  getApiV1ManagedOrders,
  postApiV1OrdersByOrderIdResolution,
  type ManagedOrderDto,
} from '@tedu-market/api-client';

export const ORDERS_PAGE_SIZE = 20;

export type OrderStatus = 'New' | 'OnHold' | 'Paid' | 'Cancelled' | 'Expired';
export type ResolutionStatus = 'Paid' | 'Cancelled';

export interface OrderCourse {
  courseId: string;
  courseTitle: string;
  price: number;
  finalPrice: number;
}

/** `amount` dương là thừa, âm là thiếu so với tổng đơn. */
export interface OrderDiscrepancy {
  expectedAmount: number;
  receivedAmount: number;
  amount: number;
  recordedAt: string;
}

export interface ManagedOrder {
  orderId: string;
  orderCode: string;
  status: OrderStatus;
  studentEmail: string | null;
  transferContent: string;
  items: OrderCourse[];
  couponCode: string | null;
  listTotal: number;
  discountAmount: number;
  finalPrice: number;
  createdAt: string;
  expiresAt: string;
  amountDiscrepancies: OrderDiscrepancy[];
}

export interface ManagedOrderPage {
  items: ManagedOrder[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
}

export type LoadResult<T> = { isSuccess: true; value: T } | { isSuccess: false };

/** `Changed`: Đơn vừa đổi trạng thái do Hook thanh toán hoặc Admin khác (FR-33). */
export type ResolveOrderResult =
  { isSuccess: true } | { isSuccess: false; failure: 'Changed' | 'Other' };

function toManagedOrder(dto: ManagedOrderDto): ManagedOrder {
  return {
    orderId: dto.orderId,
    orderCode: dto.orderCode,
    status: dto.status as OrderStatus,
    studentEmail: dto.studentEmail,
    transferContent: dto.transferContent,
    items: dto.items.map((item) => ({
      courseId: item.courseId,
      courseTitle: item.courseTitle,
      price: Number(item.price),
      finalPrice: Number(item.finalPrice),
    })),
    couponCode: dto.couponCode,
    listTotal: Number(dto.listTotal),
    discountAmount: Number(dto.discountAmount),
    finalPrice: Number(dto.finalPrice),
    createdAt: dto.createdAt,
    expiresAt: dto.expiresAt,
    amountDiscrepancies: dto.amountDiscrepancies.map((item) => ({
      expectedAmount: Number(item.expectedAmount),
      receivedAmount: Number(item.receivedAmount),
      amount: Number(item.amount),
      recordedAt: item.recordedAt,
    })),
  };
}

function errorCodeOf(error: unknown): string | undefined {
  if (typeof error !== 'object' || error === null) {
    return undefined;
  }
  const code = (error as { errorCode?: unknown }).errorCode;
  return typeof code === 'string' ? code : undefined;
}

/** Gọi `GET /api/v1/managed-orders` (Admin, FR-24): Đang chờ và Hết hạn xếp trước, rồi mới nhất trước. */
export async function listManagedOrders(
  pageNumber: number,
  status: OrderStatus | null,
): Promise<LoadResult<ManagedOrderPage>> {
  const { data, response } = await getApiV1ManagedOrders({
    query: {
      pageNumber,
      pageSize: ORDERS_PAGE_SIZE,
      ...(status === null ? {} : { status }),
    },
  });
  if (response?.ok !== true || data === undefined) {
    return { isSuccess: false };
  }
  return {
    isSuccess: true,
    value: {
      items: data.items.map(toManagedOrder),
      pageNumber: Number(data.pageNumber),
      pageSize: Number(data.pageSize),
      totalCount: Number(data.totalCount),
    },
  };
}

/** Gọi `POST /api/v1/orders/{orderId}/resolution` (Admin, FR-33). */
export async function resolveOrder(
  orderId: string,
  status: ResolutionStatus,
): Promise<ResolveOrderResult> {
  const { response, error } = await postApiV1OrdersByOrderIdResolution({
    path: { orderId },
    body: { status },
  });
  if (response?.ok === true) {
    return { isSuccess: true };
  }
  const code = response?.status === 400 ? errorCodeOf(error) : undefined;
  return {
    isSuccess: false,
    failure:
      code === 'ORDER_STATUS_CHANGED' || code === 'ORDER_STATUS_UNCHANGED' ? 'Changed' : 'Other',
  };
}
