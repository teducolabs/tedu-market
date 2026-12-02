---
date: 2026-12-02
status: Proposed
decided_on:
reconstructed: false
supersedes: []
superseded_by:
related: [FR-10, FR-11, 2026-11-11-qr-vietqr-tai-khoan-trong-appsettings.md]
cards: [T46]
---
# Mã QR dựng tại chỗ và Nội dung chuyển khoản là Mã đơn

## Bối cảnh
T46 cần Mã QR VietQR chứa đúng số tiền và Nội dung chuyển khoản, và hai Đơn không bao giờ trùng Nội dung chuyển khoản. Hook thanh toán (T47) sẽ tra Đơn từ Nội dung chuyển khoản.

## Các lựa chọn đã xem xét
- Gọi dịch vụ ảnh QR bên thứ ba (img.vietqr.io): thêm phụ thuộc mạng lúc hiển thị, khó test, không chứa được bảo đảm "đúng số tiền" ở backend. Không chọn.
- Thêm cột `transfer_content` riêng trong `orders` với chỉ mục unique: tốn migration, thêm 1 chuỗi sinh ngẫu nhiên thứ hai ngoài Mã đơn. Không chọn.
- Nội dung chuyển khoản = Mã đơn (viết hoa), chuỗi QR dựng tại chỗ theo EMVCo/VietQR: được chọn.

## Quyết định
`TransferContent` suy ra từ `OrderCode` (đã duy nhất nhờ `ux_orders_order_code`, 10 ký tự A-Z/2-9, nằm trong giới hạn 25 ký tự của VietQR); backend trả chuỗi `qrPayload` (VietQR NAPAS tới số tài khoản, kèm CRC16) để web vẽ Mã QR; không dùng thư viện hay dịch vụ mới.

## Lý do
Giữ đúng 1 nguồn định danh cho Đơn, không migration, không phụ thuộc ngoài (Tech Stack). Duy nhất theo cấu trúc chứ không nhờ xác suất.

## Đánh đổi / hệ quả
- Đổi cách sinh Mã đơn là đổi luôn Nội dung chuyển khoản; hook T47 tra Đơn theo `order_code` không phân biệt hoa thường.
- Ngân hàng có thể đổi chữ hoa/thường hoặc chèn khoảng trắng trong nội dung: T47 nên chuẩn hóa trước khi so khớp.
- Chuỗi QR chưa được kiểm bằng app ngân hàng thật, chỉ kiểm cấu trúc, số tiền, nội dung, CRC.
- Web cần thư viện vẽ QR (thẻ T53, kèm decision log nếu thêm thư viện).
