---
date: 2026-12-01
status: Proposed
decided_on:
reconstructed: false
supersedes: []
superseded_by:
related: [FR-06, FR-07, FR-29, FR-30, Cart, Coupon, 2026-12-01-coupon-pham-vi-han-dung-va-tinh-gia.md]
cards: [T43]
---
# Giỏ hàng: lưu Mã Coupon (không FK), tính Giá cuối mỗi lần đọc, thao tác idempotent

## Bối cảnh
FR-06/07/29/30 nói Giỏ hàng thêm/xóa khóa, áp Coupon, tính lại Giá cuối, chặn khóa đã mua, nhưng để ngỏ: giỏ giữ Coupon thế nào (nhất là khi Coupon bị xóa hoặc hết hạn sau lúc áp), tính Giá theo bản nào của khóa, thêm trùng/xóa khóa vắng mặt xử lý ra sao.

## Các lựa chọn đã xem xét
- Lưu `coupon_id` với FK tới `coupons`: loại, Cart sẽ ghi vào bảng của module Coupon và buộc chọn ON DELETE (SET NULL làm Coupon biến mất không báo; RESTRICT chặn Admin xóa Coupon) — trái architecture §3.
- Lưu cả Giá cuối đã tính trong giỏ: loại, lệch khi Coupon hết hạn hoặc Giá khóa đổi.
- Lưu `coupon_code` (không FK) và tính lại mỗi lần đọc: được chọn. Coupon đã xóa/hết hạn/không còn áp dụng thì giỏ giảm 0 và trả `couponIssue` thay vì lỗi, để Học viên thấy giỏ vẫn mở được.
- Tính Giá theo bản mới nhất của khóa: loại, lộ giá chưa duyệt; dùng `LastApprovedVersion` như Danh sách khóa học.
- Thêm trùng khóa trả 409/400, xóa khóa vắng mặt trả 404: loại, UI không cần phân biệt; cả hai idempotent (200, giỏ giữ nguyên).
- Xóa khóa cuối giữ Coupon: loại, giỏ trống mà còn mã gây `COUPON_NOT_APPLICABLE` khó hiểu; bỏ Coupon khi giỏ trống.

## Quyết định
`carts` (1 giỏ/Học viên, unique `student_id`, FK CASCADE tới `users`) có `coupon_code` không FK; `cart_items` (PK `cart_id`+`course_id`, FK CASCADE tới `courses`). Giá cuối tính lại mỗi lần đọc bằng `Coupon.CalculatePricing` (thêm `Coupon.FindIssue` để đọc không cần bắt exception, và `ICouponRepository.FindByCodeAsync` như log T42 dự báo). Áp Coupon chỉ ghi vào giỏ khi `CalculatePricing` thành công; lỗi theo `COUPON_NOT_FOUND`/`COUPON_EXPIRED`/`COUPON_NOT_APPLICABLE`. Thêm khóa chỉ khi khóa `Published` và Học viên chưa có `Enrollment` (`COURSE_ALREADY_OWNED`).

## Lý do
FR-07 yêu cầu lỗi rõ ràng và Giá cuối đúng; tính lại mỗi lần đọc giữ Giá cuối luôn khớp Coupon và Giá hiện hành, không có dữ liệu suy diễn bị cũ. Cart chỉ đọc Coupon/Course/Enrollment qua cổng Application (architecture §3).

## Đánh đổi / hệ quả
- Hai request đồng thời tạo giỏ lần đầu hoặc thêm cùng khóa có thể vi phạm unique/PK và trả 500; chưa xử lý vì một Học viên thao tác tuần tự trên UI (T44), thêm retry nếu gặp.
- Khóa bị gỡ khỏi `Published` sau khi đã vào giỏ vẫn nằm trong giỏ với bản đã duyệt gần nhất; T45 (Checkout) phải kiểm tra lại khóa còn bán, chưa mua và tính lại Giá cuối, không tin giỏ.
- Giá trong giỏ là Giá của bản đã duyệt tại lúc đọc, có thể đổi giữa hai lần xem.

## Bằng chứng
`backend/src/TeduMarket.Domain/Cart/Cart.cs`, `backend/src/TeduMarket.Application/Cart/CartViewBuilder.cs`, `backend/src/TeduMarket.Infrastructure/Persistence/Configurations/CartConfiguration.cs`, migration `*_CreateCarts.cs`, `backend/src/TeduMarket.Api/Cart/CartEndpoints.cs`.
