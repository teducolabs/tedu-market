---
date: 2026-12-01
status: Proposed
decided_on:
reconstructed: false
supersedes: []
superseded_by:
related: [FR-07, FR-31, Coupon, Cart]
cards: [T42]
---
# Coupon: phạm vi khóa, Hạn dùng, cách tính Giá cuối và API quản lý

## Bối cảnh
PRD chỉ nói Coupon có "% giảm, thời hạn, giới hạn khóa học" (FR-07, FR-31). Khi dựng T42 phải chốt các điểm PRD để ngỏ: "thời hạn" là một mốc hay một khoảng, "giới hạn khóa" lưu thế nào và điều gì xảy ra khi một khóa bị xóa, giảm giá áp lên khóa nào và làm tròn ra sao, API đọc có phân trang không.

## Các lựa chọn đã xem xét
- Thời hạn là khoảng (bắt đầu + kết thúc): loại, PRD chỉ nhắc "hết hạn"; thêm ngày bắt đầu khi có yêu cầu.
- Giới hạn khóa bằng bảng `coupon_courses`, không có cờ, danh sách rỗng nghĩa là mọi khóa: loại, nếu khóa bị xóa (FK CASCADE) danh sách rỗng đi và Coupon bỗng áp dụng cho mọi khóa.
- `coupon_courses` FK RESTRICT và chặn xóa Khóa học đang nằm trong Coupon: loại, buộc module Course biết module Coupon (kiến trúc §3 chỉ cho Coupon đọc Course) và thêm một lý do chặn xóa khóa.
- Cờ `applies_to_all_courses` cùng bảng `coupon_courses` (FK CASCADE): được chọn. Xóa khóa chỉ làm Coupon giới hạn mất khóa đó; hết khóa thì Coupon không áp dụng cho khóa nào (an toàn, không lộ rộng ra).
- Giảm trên cả giỏ bằng một phép tính rồi làm tròn: loại, tổng giảm lệch tuỳ cách gộp; tính theo từng khóa được áp dụng, làm tròn xuống đồng, để khi Đơn lưu từng dòng (T44) vẫn cộng khớp.
- Danh sách Coupon phân trang phía server: loại ở T42, số Coupon do Admin tạo nhỏ như Category; bảng lọc/sắp xếp/phân trang phía client là việc của thẻ sau nếu cần.

## Quyết định
Coupon có `code` (viết hoa, unique, 3-32 ký tự chữ/số/`-`/`_`), `discount_percent` 1-100, `expires_at` bắt buộc (hết hiệu lực từ đúng thời điểm đó), cờ `applies_to_all_courses` cùng `coupon_courses` (FK CASCADE tới `coupons` và `courses`); `Coupon.CalculatePricing` giảm `Giá × % ` làm tròn xuống đồng trên từng khóa được áp dụng, báo `COUPON_EXPIRED` trước rồi `COUPON_NOT_APPLICABLE` (không khóa nào trong giỏ được áp dụng); `/api/v1/coupons` (GET/POST/PUT/DELETE) chỉ Admin, GET trả mọi Coupon kèm Tiêu đề khóa, mới tạo trước; tạo mới bắt buộc Hạn dùng ở tương lai, sửa được đặt Hạn dùng quá khứ để kết thúc sớm.

## Lý do
FR-07 yêu cầu lỗi rõ ràng khi hết hạn hoặc không áp dụng được; hai `errorCode` riêng cho hai trường hợp cho phép Giỏ hàng (T43) hiện đúng thông điệp ux.md. Làm tròn xuống và tính theo dòng giữ tiền là số nguyên (`numeric(18,0)`, conventions 6.14). Cờ + CASCADE giữ Course không phụ thuộc Coupon (architecture §3).

## Đánh đổi / hệ quả
- Chưa có giới hạn số lượt dùng, ngày bắt đầu, mức giảm tối đa; thêm bằng migration khi PRD đòi.
- Xóa Khóa học trong khi Coupon giới hạn khóa đó làm Coupon mất khóa, không báo Admin.
- Mã Coupon được so sánh viết hoa; Học viên gõ thường vẫn khớp (T43 phải chuẩn hóa bằng `Coupon.ToNormalizedCode`).
- T43 phải gọi `CalculatePricing` và thêm cách tìm Coupon theo mã (chưa có ở T42, tránh làm trước phạm vi).

## Bằng chứng
`backend/src/TeduMarket.Domain/Coupon/Coupon.cs`, `backend/src/TeduMarket.Infrastructure/Persistence/Configurations/CouponConfiguration.cs`, migration `*_CreateCoupons.cs`, `backend/src/TeduMarket.Api/Coupon/CouponEndpoints.cs`.
