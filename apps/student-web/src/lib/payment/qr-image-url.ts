const QR_IMAGE_BASE_URL = 'https://vietqr.co/api/generate';

/** Mã ngân hàng ngắn mà dịch vụ ảnh QR nhận làm BankId; BIN chưa có trong bảng thì dùng thẳng BIN (dịch vụ cũng nhận BIN). */
const BANK_CODES: Readonly<Record<string, string>> = {
  '970436': 'vcb',
  '970416': 'acb',
  '970422': 'mb',
  '970407': 'tcb',
};

export interface QrImageInput {
  bankBin: string;
  accountNumber: string;
  accountName: string;
  amount: number | string;
  transferContent: string;
}

/**
 * URL ảnh Mã QR (VietQR) do dịch vụ ngoài vẽ từ tài khoản nhận, số tiền và Nội dung chuyển khoản của Đơn (FR-10).
 * BankId là mã ngân hàng ngắn (vd 970436 → vcb); số tiền làm tròn xuống đồng; tên tài khoản và Nội dung chuyển khoản được mã hóa URL.
 */
export function buildQrImageUrl(input: QrImageInput): string {
  const amount = String(Math.floor(Number(input.amount)));
  const segments = [
    BANK_CODES[input.bankBin] ?? input.bankBin,
    input.accountNumber,
    input.accountName,
    amount,
    input.transferContent,
  ].map((segment) => encodeURIComponent(segment));
  return `${QR_IMAGE_BASE_URL}/${segments.join('/')}?style=2&logo=1&isMask=0`;
}
