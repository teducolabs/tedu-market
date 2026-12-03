---
date: 2026-12-03
status: Proposed
decided_on:
reconstructed: false
supersedes: []
superseded_by:
related: [FR-15, FR-16, 2026-12-01-gio-hang-web-hoc-vien-server-action-va-vao-hoc-tu-my-courses.md]
cards: [T54]
---
# Thẻ khóa ở Khóa học của tôi tạm trỏ về Chi tiết khóa học

## Bối cảnh
ux.md (luồng Học) nói chọn khóa ở Khóa học của tôi thì vào Trang học, nhưng Trang học là thẻ T58 (phụ thuộc T54) nên chưa có route để trỏ tới.

## Các lựa chọn đã xem xét
- Trỏ tới route Trang học giả định (`/learn/...`): link chết cho tới T58, dễ chọn sai route.
- Thẻ không bấm được: Học viên không đi đâu được từ danh sách.
- Trỏ tới `/courses/{slug}`: Chi tiết khóa học đã có nút Vào học cho Học viên có Enrollment (T41).

## Quyết định
Thẻ khóa trong `MyCoursesView` trỏ tới `/courses/{slug}`; T58 đổi thành Trang học.

## Lý do
Không tạo route đoán trước, không link chết; dùng màn hình đã có.

## Đánh đổi / hệ quả
Thêm một bước bấm (Vào học) tới khi T58 xong; T58 phải sửa liên kết này (comment trong `my-courses-view.tsx` nhắc T58).

## Bằng chứng
Agent chọn tạm trong phiên làm T54; chủ dự án chưa xác nhận.
