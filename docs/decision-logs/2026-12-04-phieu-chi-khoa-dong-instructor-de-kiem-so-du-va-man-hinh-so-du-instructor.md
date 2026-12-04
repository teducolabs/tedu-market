---
date: 2026-12-04
status: Proposed
decided_on:
reconstructed: false
supersedes: []
superseded_by:
related: [FR-48, NFR-04, 2026-11-11-phieu-chi-admin-chon-so-tien-ke-toan-ngoai-he-thong.md, 2026-12-04-duyet-khoan-chia-bang-update-co-dieu-kien-va-so-du-tinh-tu-khoan-chia-da-duyet.md]
cards: [T62]
---
# Tạo Phiếu chi: khóa dòng Hồ sơ Instructor để kiểm Số dư; Số dư Instructor lấy qua endpoint riêng

## Bối cảnh
T62 cho Admin Tạo phiếu chi, số tiền không được vượt Số dư (FR-48, đã chốt). Hai Admin có thể tạo Phiếu chi cho cùng một Instructor cùng lúc; nếu mỗi bên tự đọc Số dư rồi ghi thì cả hai cùng qua kiểm tra và Số dư thành âm (NFR-04). Màn hình cũng cần danh sách Instructor kèm Số dư để chọn, mà chưa endpoint nào trả Số dư theo Instructor.

## Các lựa chọn đã xem xét
- Đọc Số dư rồi INSERT không khóa: không chọn, trái "không vượt Số dư" khi chạy song song.
- Một câu `INSERT ... SELECT ... WHERE <Số dư> >= số tiền`: không chọn, ở READ COMMITTED các truy vấn con dùng cùng snapshot nên hai câu song song vẫn cùng thấy Số dư cũ.
- Cột `balance` trên Hồ sơ Instructor cập nhật có điều kiện: không chọn, thêm nguồn sự thật thứ hai (đã loại ở T61).
- Transaction: `SELECT ... FOR UPDATE` dòng `instructor_profiles`, tính Số dư (tổng Khoản chia đã duyệt trừ tổng Phiếu chi), INSERT nếu đủ: được chọn; Phiếu chi cùng Instructor xếp hàng, mỗi câu truy vấn sau khóa thấy Phiếu chi trước đã commit.
- Danh sách Instructor kèm Số dư: dùng lại danh sách người dùng (T40): không chọn, không có Số dư và phải gọi N lần. Endpoint riêng `GET /api/v1/instructor-balances` trả toàn bộ Instructor (không phân trang): được chọn.

## Quyết định
`IPayoutCreator.TryCreateAsync` (Infrastructure `PayoutCreator`) chạy transaction khóa dòng Hồ sơ Instructor rồi kiểm Số dư và ghi `payouts`. Số tiền bằng đúng Số dư là hợp lệ (Số dư về 0). `Balance` ở `IRevenueShareReader.GetBalanceAsync` giờ trừ tổng Phiếu chi. Thêm `GET /api/v1/payouts` (phân trang, mới nhất trước), `POST /api/v1/payouts`, `GET /api/v1/instructor-balances`; cả ba chỉ Admin. Hệ thống ở tầng Phiếu chi không có sửa/xóa (đối soát Số dư dựa vào Phiếu chi đã tạo, đúng log 2026-11-11).

## Lý do
Giữ một nguồn sự thật cho tiền, đúng với T61; khóa dòng là cách đơn giản nhất để NFR-04 đúng ở READ COMMITTED mà không cần mức cô lập Serializable và vòng thử lại.

## Đánh đổi / hệ quả
`instructor-balances` không phân trang: đủ cho số Instructor MVP, cần phân trang/tìm kiếm khi danh sách lớn. Số dư tính bằng SUM mỗi lần đọc. Phiếu chi đã tạo không hủy được trong hệ thống; nếu kế toán không chuyển thật thì chưa có cách hoàn lại (ngoài phạm vi, xem báo cáo T62).

## Bằng chứng
Agent chọn tạm khi làm T62; chủ dự án chưa xác nhận. Test song song: `PayoutTests` › `Create_TwelveParallelPayoutsOfHalfBalance_ExactlyTwoSucceedAsync`.
