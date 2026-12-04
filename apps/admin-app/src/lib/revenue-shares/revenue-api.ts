import { getApiV1Revenue, type InstructorRevenueDto } from '@tedu-market/api-client';

export interface InstructorRevenue {
  instructorProfileId: string;
  instructorDisplayName: string | null;
  revenue: number;
  orderCount: number;
  shareAmount: number;
  balance: number;
}

export interface RevenueDashboard {
  items: InstructorRevenue[];
  totalRevenue: number;
}

export type LoadResult<T> = { isSuccess: true; value: T } | { isSuccess: false };

const VIETNAM_OFFSET = '+07:00';
const DAY_IN_MILLISECONDS = 86_400_000;

/** Đầu ngày `YYYY-MM-DD` theo GMT+7 (ux.md mục 4), dạng ISO có múi giờ. */
export function startOfDay(date: string): string {
  return `${date}T00:00:00${VIETNAM_OFFSET}`;
}

/** Đầu ngày kế tiếp theo GMT+7: API loại trừ mốc `to`, nên "Đến ngày" được tính trọn ngày chọn. */
export function startOfNextDay(date: string): string {
  const next = new Date(Date.parse(`${date}T00:00:00Z`) + DAY_IN_MILLISECONDS);
  return startOfDay(next.toISOString().slice(0, 10));
}

function toInstructorRevenue(dto: InstructorRevenueDto): InstructorRevenue {
  return {
    instructorProfileId: dto.instructorProfileId,
    instructorDisplayName: dto.instructorDisplayName ?? null,
    revenue: Number(dto.revenue),
    orderCount: Number(dto.orderCount),
    shareAmount: Number(dto.shareAmount),
    balance: Number(dto.balance),
  };
}

/**
 * Gọi `GET /api/v1/revenue` (FR-25). `fromDate`/`toDate` dạng `YYYY-MM-DD` (GMT+7, cả hai đầu đều tính); bỏ trống là không giới hạn.
 * Admin nhận mọi Instructor, Instructor chỉ nhận phần của mình.
 */
export async function getRevenueDashboard(
  fromDate: string,
  toDate: string,
): Promise<LoadResult<RevenueDashboard>> {
  const { data, response } = await getApiV1Revenue({
    query: {
      ...(fromDate === '' ? {} : { from: startOfDay(fromDate) }),
      ...(toDate === '' ? {} : { to: startOfNextDay(toDate) }),
    },
  });
  if (response?.ok !== true || data === undefined) {
    return { isSuccess: false };
  }
  return {
    isSuccess: true,
    value: { items: data.items.map(toInstructorRevenue), totalRevenue: Number(data.totalRevenue) },
  };
}
