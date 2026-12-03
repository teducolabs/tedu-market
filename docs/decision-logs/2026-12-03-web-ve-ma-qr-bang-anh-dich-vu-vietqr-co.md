---
date: 2026-12-03
status: Proposed
decided_on:
reconstructed: false
supersedes: []
superseded_by:
related: [FR-10, FR-11, 2026-12-02-ma-qr-vietqr-dung-tai-cho-noi-dung-chuyen-khoan-la-ma-don.md, 2026-11-11-qr-vietqr-tai-khoan-trong-appsettings.md]
cards: [T53]
---
# Web học viên hiển thị Mã QR bằng ảnh của dịch vụ vietqr.co

## Bối cảnh
T53 phải vẽ Mã QR ở màn hình Thanh toán. Log T46 đã loại phương án dịch vụ ảnh QR bên thứ ba (img.vietqr.io) vì phụ thuộc mạng, khó test; thêm thư viện vẽ QR cần log riêng (6.16) và việc cài thư viện chưa được cho phép. Chủ dự án chỉ định dùng URL ảnh `https://vietqr.co/api/generate/{BankId}/{AccountNo}/{AccountName}/{Amount}/{TransferContent}?style=2&logo=1&isMask=0`.

## Các lựa chọn đã xem xét
- Thư viện vẽ QR (`qrcode`) từ `qrPayload` của backend: không phụ thuộc dịch vụ ngoài lúc hiển thị, nhưng thêm thư viện ngoài Tech Stack; chưa được cho phép cài.
- Tự viết bộ mã hóa QR: tốn công, dễ sai; không chọn.
- Ảnh từ `vietqr.co` dựng bằng `bankBin`, `accountNumber`, `accountName`, `amount`, `transferContent` của `OrderPaymentDto`: được chọn theo chỉ định của chủ dự án.

## Quyết định
`buildQrImageUrl` (`apps/student-web/src/lib/payment/qr-image-url.ts`) dựng URL ảnh từ các trường của `OrderPaymentDto` (BankId = mã ngân hàng ngắn đổi từ `bankBin` theo bảng nhỏ trong file, ví dụ 970436 → `vcb`; BIN chưa có trong bảng thì dùng thẳng BIN; tên và Nội dung chuyển khoản mã hóa URL, số tiền làm tròn xuống đồng); màn hình Thanh toán hiển thị ảnh đó bằng `next/image` `unoptimized`. Web không dùng `qrPayload`.

## Lý do
Chỉ định của chủ dự án; không thêm phụ thuộc vào Tech Stack; backend vẫn là nguồn duy nhất của số tiền, tài khoản và Nội dung chuyển khoản.

## Đánh đổi / hệ quả
- Trình duyệt Học viên gửi số tài khoản nhận, tên tài khoản, số tiền và Mã đơn tới `vietqr.co`; dịch vụ ngừng hoạt động hoặc chậm thì không có ảnh QR (Học viên vẫn thấy số tiền và Nội dung chuyển khoản để chuyển tay, nhưng chưa có ảnh dự phòng khi ảnh lỗi).
- Bảng BIN → mã ngân hàng chỉ có vcb, acb, mb, tcb; ngân hàng khác phải bổ sung hoặc dùng BIN.
- Chưa kiểm được dịch vụ này bằng app ngân hàng thật; e2e dùng API giả, không gọi `vietqr.co` thật.
- `qrPayload` của backend (T46) tạm không dùng ở web; có thể bỏ hoặc dùng làm phương án dự phòng sau.
- Nội dung chuyển khoản trong ảnh là `transferContent` do API trả (= Mã đơn, hook T47 tra Đơn theo giá trị này). Chủ dự án có nhắc quy ước `tedu{OrderId}`: chưa áp dụng vì sẽ không khớp hook (cần xác nhận, xem báo cáo T53).

## Bằng chứng
Agent chọn theo chỉ định trong phiên làm T53; chủ dự án chưa xác nhận. `apps/student-web/src/lib/payment/qr-image-url.ts`, `components/payment/payment-view.tsx`.
