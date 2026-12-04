import {
  getApiV1InstructorBalances,
  getApiV1Payouts,
  postApiV1Payouts,
  type InstructorBalanceDto,
  type PayoutDto,
} from '@tedu-market/api-client';

export const PAYOUTS_PAGE_SIZE = 20;

export interface InstructorBalance {
  instructorProfileId: string;
  instructorDisplayName: string | null;
  balance: number;
}

export interface Payout {
  payoutId: string;
  instructorDisplayName: string | null;
  amount: number;
  createdAt: string;
}

export interface PayoutPage {
  items: Payout[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
}

export type LoadResult<T> = { isSuccess: true; value: T } | { isSuccess: false };

/** `ExceedsBalance`: số tiền vượt Số dư lúc gửi (Số dư đã đổi); `NotFound`: Instructor không còn. */
export type CreatePayoutResult =
  | { isSuccess: true; balance: number }
  | { isSuccess: false; failure: 'ExceedsBalance' | 'NotFound' | 'Other' };

function errorCodeOf(error: unknown): string | undefined {
  if (typeof error !== 'object' || error === null) {
    return undefined;
  }
  const code = (error as { errorCode?: unknown }).errorCode;
  return typeof code === 'string' ? code : undefined;
}

function toInstructorBalance(dto: InstructorBalanceDto): InstructorBalance {
  return {
    instructorProfileId: dto.instructorProfileId,
    instructorDisplayName: dto.instructorDisplayName ?? null,
    balance: Number(dto.balance),
  };
}

function toPayout(dto: PayoutDto): Payout {
  return {
    payoutId: dto.payoutId,
    instructorDisplayName: dto.instructorDisplayName ?? null,
    amount: Number(dto.amount),
    createdAt: dto.createdAt,
  };
}

/** Gọi `GET /api/v1/instructor-balances` (Admin, FR-48): Instructor kèm Số dư để chọn khi Tạo phiếu chi. */
export async function listInstructorBalances(): Promise<LoadResult<InstructorBalance[]>> {
  const { data, response } = await getApiV1InstructorBalances();
  if (response?.ok !== true || data === undefined) {
    return { isSuccess: false };
  }
  return { isSuccess: true, value: data.map(toInstructorBalance) };
}

/** Gọi `GET /api/v1/payouts` (Admin, FR-48): Phiếu chi, mới nhất trước. */
export async function listPayouts(pageNumber: number): Promise<LoadResult<PayoutPage>> {
  const { data, response } = await getApiV1Payouts({
    query: { pageNumber, pageSize: PAYOUTS_PAGE_SIZE },
  });
  if (response?.ok !== true || data === undefined) {
    return { isSuccess: false };
  }
  return {
    isSuccess: true,
    value: {
      items: data.items.map(toPayout),
      pageNumber: Number(data.pageNumber),
      pageSize: Number(data.pageSize),
      totalCount: Number(data.totalCount),
    },
  };
}

/** Gọi `POST /api/v1/payouts` (Admin, FR-48); trả Số dư mới của Instructor sau khi trừ Phiếu chi. */
export async function createPayout(
  instructorProfileId: string,
  amount: number,
): Promise<CreatePayoutResult> {
  const { data, response, error } = await postApiV1Payouts({
    body: { instructorProfileId, amount },
  });
  if (response?.ok === true && data !== undefined) {
    return { isSuccess: true, balance: Number(data.balance) };
  }
  if (response?.status === 404) {
    return { isSuccess: false, failure: 'NotFound' };
  }
  const isExceeding = response?.status === 400 && errorCodeOf(error) === 'PAYOUT_EXCEEDS_BALANCE';
  return { isSuccess: false, failure: isExceeding ? 'ExceedsBalance' : 'Other' };
}
