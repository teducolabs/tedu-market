---
date: 2026-12-04
status: Proposed
decided_on:
reconstructed: false
supersedes: []
superseded_by:
related: [FR-25, FR-38, 2026-12-04-khoan-chia-ghi-trong-recorder-don-paid-va-sao-chep-ty-le-vao-order-items.md]
cards: [T63]
---
# Doanh thu theo Instructor: mốc thời gian là lúc ghi Khoản chia của Đơn Đã thanh toán

## Bối cảnh
FR-25 cần Doanh thu theo Instructor và khoảng thời gian chọn, khớp tổng Đơn Đã thanh toán. `orders` không lưu thời điểm Đã thanh toán (chỉ `created_at`, `expires_at`), nên chưa có cột để lọc khoảng thời gian.

## Các lựa chọn đã xem xét
- Lọc theo `orders.created_at`: không chọn, Đơn tạo hôm trước nhưng trả hôm sau bị tính sai ngày; Đơn `Expired` rồi Admin chuyển `Paid` lệch hàng ngày.
- Thêm cột `orders.paid_at` + migration, ghi ở mọi chỗ chuyển `Paid` (Hook, Xử lý đơn): không chọn trong T63, đổi cả luồng ghi `Paid` (mục 6.9) ngoài phạm vi thẻ và không có dữ liệu cũ để điền.
- Dùng `revenue_shares.created_at`: được chọn. Khoản chia được ghi trong cùng transaction với lúc Đơn sang `Paid` (T60, `IRevenueShareRecorder`), mỗi (Đơn, Khóa học) đúng một dòng và không ghi lại khi Đơn `Cancelled` rồi `Paid` lại.

## Quyết định
Doanh thu của Instructor trong [from, to) = tổng `order_items.final_price` của các dòng Đơn có Khoản chia với `created_at` trong khoảng, và Đơn đang ở trạng thái `Paid` (Đơn đã `Cancelled` không tính). `from` tính, `to` không tính; bỏ trống là không giới hạn. Khoản chia hiển thị = tổng `revenue_shares.amount` của cùng các dòng; Số dư là số hiện tại, không phụ thuộc khoảng. Instructor luôn bị giới hạn ở Hồ sơ Instructor của chính mình trong Handler; endpoint không nhận mã Instructor.

## Lý do
Giữ nguyên luồng ghi `Paid`, một nguồn sự thật, kết quả khớp tổng Đơn `Paid` (kiểm ở integration test).

## Đánh đổi / hệ quả
Mốc thời gian là lúc ghi Khoản chia, trùng lúc Đơn sang `Paid` ở lần đầu nhưng không dời theo nếu Đơn `Cancelled` rồi `Paid` lại. Đơn `Paid` đã đảo về `Cancelled` rồi `Paid` lại vẫn tính ở ngày `Paid` lần đầu. Nếu sau này thêm `orders.paid_at` thì đổi nguồn mốc ở `RevenueDapperReader`. Dashboard liệt kê mọi Hồ sơ Instructor (kể cả Doanh thu 0), không phân trang.

## Bằng chứng
Agent chọn tạm khi làm T63; chủ dự án chưa xác nhận. Test: `RevenueDashboardTests` › `Get_Admin_RangeKeepsOnlyOrdersPaidInsideIncludingFromExcludingToAsync`, `Get_Admin_CancelledOrderIsNotCountedAsync`.
