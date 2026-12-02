---
date: 2026-12-02
status: Active
decided_on: 2026-12-02
reconstructed: false
supersedes: []
superseded_by:
related: [FR-12, FR-13, FR-53, NFR-04, 2026-11-11-hook-don-het-han-da-huy-tra-200-dang-cho.md, 2026-12-02-hook-thanh-toan-ghi-paid-payment-outbox-trong-recorder.md]
cards: [T49]
---
# Hook sai tiền hoặc Đơn đóng: ghi Payment và Chênh lệch tiền, Đơn sang Đang chờ

## Bối cảnh
FR-13 (sai số tiền → Đang chờ, ghi chênh lệch, 400) và FR-53 (Đơn Hết hạn/Đã hủy → Đang chờ, 200) chưa nói rõ khi cả hai xảy ra cùng lúc (Đơn Hết hạn mà tiền sai), cách lưu Chênh lệch tiền, và việc ghi trong race với job hết hạn.

## Các lựa chọn đã xem xét
- Đơn đóng + sai tiền trả 200 (theo FR-53): agent chọn tạm ban đầu, chủ dự án bác.
- Đơn đóng + sai tiền vẫn trả 400 `AMOUNT_MISMATCH` (theo FR-13), vẫn ghi Chênh lệch tiền: được chọn.
- Chênh lệch tiền là cột trên `payments`: không chọn, vì glossary coi đây là khái niệm riêng và Admin cần xem theo Đơn.
- Mở rộng `IOrderPaidRecorder` thay vì cổng mới: không chọn, hai việc có điều kiện UPDATE và dữ liệu ghi khác nhau.

## Quyết định
Cổng riêng `IOrderOnHoldRecorder`: một transaction gồm `UPDATE … SET status = 'OnHold' WHERE status <> 'Paid'`, ghi `Payment` mỗi lần Hook báo, và bảng `amount_discrepancies` (`expected_amount`, `received_amount`, `amount` có dấu) khi số tiền khác Giá cuối. Sai tiền luôn trả 400 `AMOUNT_MISMATCH` (sau khi đã ghi), kể cả Đơn đã đóng; đúng tiền mà Đơn đã đóng trả 200 `OnHold`. Đơn đã Đã thanh toán gọi lại thì 200, không ghi gì.

## Lý do
FR-53 chốt "200 vì đã ghi nhận" cho khoản tiền đúng; sai số tiền luôn báo 400 (FR-13) theo chủ dự án. UPDATE có điều kiện giữ NFR-04.

## Đánh đổi / hệ quả
Hook gọi lặp với sai tiền ghi thêm 1 `Payment` và 1 Chênh lệch tiền mỗi lần (không khử trùng vì chưa có mã giao dịch bắt buộc). Đơn Đã hủy có thể quay về Đang chờ. Đơn `OnHold` không bị job hết hạn đụng (job chỉ đổi `New`/`Expired`).

## Bằng chứng
Chủ dự án chốt 2026-12-02: Đơn đóng mà sai tiền vẫn phải trả `AMOUNT_MISMATCH`. Các điểm còn lại (cổng riêng, bảng `amount_discrepancies`, Payment mỗi lần Hook) do agent chọn, chưa xác nhận.
