const VIETNAM_UTC_OFFSET = '+07:00';
const DATE_TIME_LOCAL_PATTERN = /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}$/;

/** Giá trị ô `datetime-local` (giờ GMT+7, ux.md mục 4) đổi sang chuỗi ISO UTC để gửi API; trống hoặc sai định dạng trả `null`. */
export function toExpiresAtIso(localValue: string): string | null {
  if (!DATE_TIME_LOCAL_PATTERN.test(localValue)) {
    return null;
  }
  const date = new Date(`${localValue}:00${VIETNAM_UTC_OFFSET}`);
  return Number.isNaN(date.getTime()) ? null : date.toISOString();
}

/** Ngược lại: thời điểm ISO đổi sang giá trị `datetime-local` theo GMT+7 để nạp vào form sửa. */
export function toDateTimeLocalValue(iso: string): string {
  const shifted = new Date(new Date(iso).getTime() + 7 * 60 * 60 * 1000);
  return shifted.toISOString().slice(0, 16);
}

/** Coupon hết hạn khi tới hoặc quá Hạn dùng. */
export function isCouponExpired(expiresAt: string, now: Date): boolean {
  return now.getTime() >= new Date(expiresAt).getTime();
}

/** Phần trăm giảm hiển thị `20%`. */
export function formatDiscountPercent(discountPercent: number): string {
  return `${String(discountPercent)}%`;
}
