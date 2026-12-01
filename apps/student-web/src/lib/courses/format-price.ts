const PRICE_FORMAT = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 0 });

/** Tiền hiển thị `1.200.000 ₫` (ux.md mục 4). Giá có thể về dạng chuỗi từ JSON. */
export function formatPrice(price: number | string): string {
  const amount = typeof price === 'number' ? price : Number(price);
  return `${PRICE_FORMAT.format(Number.isFinite(amount) ? amount : 0)} ₫`;
}
