import {
  getApiV1RevenueSharesPending,
  postApiV1RevenueSharesByRevenueShareIdApproval,
  type PendingShareDto,
} from '@tedu-market/api-client';

export const PENDING_SHARES_PAGE_SIZE = 20;

export interface PendingShare {
  revenueShareId: string;
  orderCode: string;
  courseTitle: string;
  instructorDisplayName: string | null;
  amount: number;
  shareRate: number;
  createdAt: string;
}

export interface PendingSharePage {
  items: PendingShare[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
}

export type LoadResult<T> = { isSuccess: true; value: T } | { isSuccess: false };

/** `AlreadyApproved`: Khoản chia đã được Admin khác duyệt hoặc không còn (FR-47). */
export type ApproveShareResult =
  { isSuccess: true; balance: number } | { isSuccess: false; failure: 'AlreadyApproved' | 'Other' };

function errorCodeOf(error: unknown): string | undefined {
  if (typeof error !== 'object' || error === null) {
    return undefined;
  }
  const code = (error as { errorCode?: unknown }).errorCode;
  return typeof code === 'string' ? code : undefined;
}

function toPendingShare(dto: PendingShareDto): PendingShare {
  return {
    revenueShareId: dto.revenueShareId,
    orderCode: dto.orderCode,
    courseTitle: dto.courseTitle,
    instructorDisplayName: dto.instructorDisplayName,
    amount: Number(dto.amount),
    shareRate: Number(dto.shareRate),
    createdAt: dto.createdAt,
  };
}

/** Gọi `GET /api/v1/revenue-shares/pending` (Admin, FR-47): Khoản chia chờ duyệt, cũ nhất trước. */
export async function listPendingShares(pageNumber: number): Promise<LoadResult<PendingSharePage>> {
  const { data, response } = await getApiV1RevenueSharesPending({
    query: { pageNumber, pageSize: PENDING_SHARES_PAGE_SIZE },
  });
  if (response?.ok !== true || data === undefined) {
    return { isSuccess: false };
  }
  return {
    isSuccess: true,
    value: {
      items: data.items.map(toPendingShare),
      pageNumber: Number(data.pageNumber),
      pageSize: Number(data.pageSize),
      totalCount: Number(data.totalCount),
    },
  };
}

/** Gọi `POST /api/v1/revenue-shares/{revenueShareId}/approval` (Admin, FR-47); trả Số dư mới của Instructor. */
export async function approveRevenueShare(revenueShareId: string): Promise<ApproveShareResult> {
  const { data, response, error } = await postApiV1RevenueSharesByRevenueShareIdApproval({
    path: { revenueShareId },
  });
  if (response?.ok === true && data !== undefined) {
    return { isSuccess: true, balance: Number(data.balance) };
  }
  const isAlreadyApproved =
    response?.status === 404 ||
    (response?.status === 400 && errorCodeOf(error) === 'REVENUE_SHARE_ALREADY_APPROVED');
  return { isSuccess: false, failure: isAlreadyApproved ? 'AlreadyApproved' : 'Other' };
}
