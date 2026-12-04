---
date: 2026-12-04
status: Proposed
decided_on:
reconstructed: false
supersedes: []
superseded_by:
related: [FR-47, FR-48, NFR-04, 2026-11-11-chi-tra-instructor-qua-phieu-chi.md, 2026-12-04-khoan-chia-ghi-trong-recorder-don-paid-va-sao-chep-ty-le-vao-order-items.md]
cards: [T61]
---
# Duyệt Khoản chia bằng UPDATE có điều kiện; Số dư tính từ Khoản chia đã duyệt, không lưu cột

## Bối cảnh
T61 cho Admin Duyệt Khoản chia (`PendingShare` → `ApprovedShare`) và cộng vào Số dư của Instructor. Hai Admin có thể bấm Duyệt cùng lúc; Phiếu chi (T62) chưa có bảng nhưng Số dư phải trừ Phiếu chi.

## Các lựa chọn đã xem xét
- Đọc Khoản chia, đổi trạng thái trong Domain, `SaveChanges`: không chọn, hai lời gọi song song cùng thấy `PendingShare` và đều thành công (trái "không thể duyệt hai lần").
- UPDATE `WHERE status = 'PendingShare'` (cùng cách `Paid` ở Hook): được chọn; 0 dòng đổi thì phân biệt không tìm thấy (404) và đã duyệt (400 `REVENUE_SHARE_ALREADY_APPROVED`).
- Lưu cột `balance` trên Hồ sơ Instructor: không chọn, thêm một nguồn sự thật phải giữ khớp với Khoản chia và Phiếu chi.
- Tính Số dư lúc đọc: được chọn; `Balance` = tổng `amount` Khoản chia `ApprovedShare` của Instructor (T62 sẽ trừ tổng Phiếu chi trong cùng truy vấn `IRevenueShareReader.GetBalanceAsync`).

## Quyết định
`IRevenueShareApprover.TryApproveAsync` (Infrastructure) chạy UPDATE có điều kiện, ghi `approved_at`, `approved_by_user_id`. Số dư không có cột riêng, tính bằng `SUM(amount)` trên `revenue_shares` theo `instructor_profile_id`. `POST /api/v1/revenue-shares/{id}/approval` trả Số dư mới; không có modal xác nhận (cùng Duyệt khóa học).

## Lý do
NFR-04 (đúng một lần dưới tải song song) và tránh hai nguồn sự thật cho tiền. Index `(instructor_profile_id, status)` đã có từ T60 nên SUM rẻ.

## Đánh đổi / hệ quả
Số dư đọc mỗi lần bằng SUM; nếu số Khoản chia lớn mới cần bảng tổng hợp. Giữa lúc UPDATE và đọc Số dư có thể có Khoản chia khác của Instructor được duyệt, nên Số dư trả về có thể gồm cả khoản đó (vẫn đúng tại thời điểm đọc). Màn hình Khoản chia chờ duyệt chưa hiện Số dư (ux.md để T62/T63).

## Bằng chứng
Agent chọn tạm khi làm T61; chủ dự án chưa xác nhận.
