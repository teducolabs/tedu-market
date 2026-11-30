/** Tiền hiển thị `1.200.000 ₫` (ux.md mục 4). */
export function formatPrice(price: number): string {
  return `${new Intl.NumberFormat('vi-VN').format(price)} ₫`;
}

/** Ngày hiển thị `dd/MM/yyyy HH:mm`, múi giờ GMT+7 (ux.md mục 4). */
export function formatDateTime(value: string): string {
  const parts = new Intl.DateTimeFormat('en-GB', {
    timeZone: 'Asia/Ho_Chi_Minh',
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
    hourCycle: 'h23',
  }).formatToParts(new Date(value));
  const part = (type: string) => parts.find((item) => item.type === type)?.value ?? '';
  return `${part('day')}/${part('month')}/${part('year')} ${part('hour')}:${part('minute')}`;
}

/** Ô nhập tiền chỉ nhận số: bỏ mọi ký tự không phải chữ số và số 0 đứng đầu, tối đa 18 chữ số (kiểu `numeric(18,0)`). */
export function toPriceDigits(text: string): string {
  const digits = text.replaceAll(/\D/g, '').slice(0, 18);
  return digits.replace(/^0+(?=\d)/, '');
}

/** Chuỗi chữ số hiển thị có phân cách nghìn bằng dấu chấm; rỗng giữ rỗng. */
export function groupPriceDigits(digits: string): string {
  return digits.replaceAll(/\B(?=(\d{3})+(?!\d))/g, '.');
}
