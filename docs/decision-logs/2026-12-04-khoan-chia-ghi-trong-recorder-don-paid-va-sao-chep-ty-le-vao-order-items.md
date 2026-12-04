---
date: 2026-12-04
status: Proposed
decided_on:
reconstructed: false
supersedes: []
superseded_by:
related: [FR-38, NFR-04, NFR-05, 2026-11-11-ty-le-chia-sao-chep-vao-order-khi-hoan-thanh.md, 2026-12-03-ty-le-chia-so-nguyen-phan-tram-mac-dinh-70.md]
cards: [T60]
---
# Khoản chia ghi trong recorder của Đơn Đã thanh toán, tỷ lệ sao chép vào dòng Đơn

## Bối cảnh
T60 phải sao chép tỷ lệ vào Đơn và ghi Khoản chia chờ duyệt cùng transaction khi Đơn Đã thanh toán. Đơn thành `Paid` ở hai nơi: `OrderPaidRecorder` (Hook) và `OrderResolutionRecorder` (Admin Xử lý đơn). Đơn có thể `Paid` → `Cancelled` → `Paid` lại. Tỷ lệ cần lưu theo từng khóa (mỗi khóa có thể thuộc Instructor khác nhau).

## Các lựa chọn đã xem xét
- Ghi Khoản chia trong Outbox handler (như Enrollment): không chọn, không cùng transaction với `Paid` (trái FR-38, NFR-05).
- Lặp logic trong hai recorder: không chọn, dễ lệch nhau.
- Cổng `IRevenueShareRecorder` (Application) do Infrastructure cài, hai recorder gọi trong transaction đang mở: được chọn.
- Lưu tỷ lệ ở cấp `orders`: không chọn, một Đơn nhiều khóa của nhiều Instructor; chọn cột `order_items.share_rate`.
- Đơn `Paid` lại sau khi hủy: ghi đè tỷ lệ/Khoản chia theo tỷ lệ mới: không chọn; giữ tỷ lệ đã sao chép lần đầu và không tạo Khoản chia thứ hai (unique Đơn+Khóa).

## Quyết định
`IRevenueShareRecorder.RecordAsync` chạy trong transaction của recorder sau UPDATE có điều kiện: tỷ lệ = `order_items.share_rate` có sẵn, nếu không thì tỷ lệ riêng của Instructor, nếu không thì Tỷ lệ chia chung; sao chép bằng UPDATE `WHERE share_rate IS NULL`; thêm `RevenueShare` `PendingShare` cho khóa chưa có (số tiền = Giá cuối × tỷ lệ, làm tròn xuống đồng). Bảng `revenue_shares` unique `(order_id, course_id)`.

## Lý do
NFR-04/05: cùng transaction với `Paid`, chỉ bên thắng UPDATE có điều kiện mới ghi nên Hook song song vẫn đúng 1 Khoản chia. Làm tròn xuống đồng cùng quy ước `DiscountAmount`.

## Đánh đổi / hệ quả
Recorder của Order/Payment gọi sang Revenue qua cổng, và Revenue ghi cột `order_items.share_rate` của Order (kiến trúc đã quy định Order giữ tỷ lệ sao chép). Hủy Đơn `Paid` chưa đảo Khoản chia (vấn đề mở FR-33). Phần dư do làm tròn xuống thuộc nền tảng.

## Bằng chứng
Agent chọn tạm khi làm T60; chủ dự án chưa xác nhận.
