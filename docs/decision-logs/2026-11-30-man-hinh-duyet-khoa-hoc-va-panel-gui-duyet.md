---
date: 2026-11-30
status: Proposed
decided_on:
reconstructed: false
supersedes: []
superseded_by:
related: [FR-21, FR-36, FR-49, FR-51, CourseApproval, Resubmit, 2026-11-30-api-vong-doi-duyet-khoa-hoc-va-ly-do-tu-choi.md]
cards: [T35]
---
# Màn hình Duyệt khóa học, panel Gửi duyệt trong form sửa và ô nhập trong modal

## Bối cảnh
T35 cần giao diện cho vòng đời duyệt (API đã có từ T29). ux.md chốt luồng nhưng không chốt: Gửi duyệt/Gửi lại đặt ở đâu, Admin xem khóa Chờ duyệt (khóa học) ở màn hình nào, và modal Từ chối chứa ô nhập Lý do từ chối bằng component nào.

## Các lựa chọn đã xem xét
- Gửi duyệt ở cột thao tác của bảng Khóa học: không chọn, bảng chỉ tối đa 2 nút và checklist/banner Lý do từ chối không có chỗ hiển thị.
- Panel "Trạng thái" đầu form sửa `/courses/:courseId` (badge, checklist, banner, nút): được chọn.
- Admin Duyệt/Từ chối chỉ ở màn hình chi tiết: không chọn, vì ux.md yêu cầu "làm mới hàng" khi Admin khác xử lý trước.
- Duyệt/Từ chối ngay ở hàng đợi `/course-approvals`, thêm màn hình chi tiết `/course-approvals/:courseId` để xem đủ thông tin và Bài học: được chọn.
- Component modal riêng cho Từ chối: không chọn; thêm `children` tùy chọn cho `ConfirmDialog` (ô nhập đặt giữa mô tả và nút).

## Quyết định
- Panel Gửi duyệt nằm trên form sửa; Gửi duyệt/Gửi lại bị khóa khi form còn thay đổi chưa lưu vì API chỉ gửi bản đã lưu; Gửi duyệt còn bị khóa và nêu lý do khi khóa chưa có Bài học.
- Admin bấm Gửi duyệt thì khóa Đã đăng ngay (theo T29), toast "Đã đăng khóa học".
- Hàng đợi dùng `GET /managed-courses?status=PendingApproval`, không thêm endpoint.
- Panel hiện "Lịch sử từ chối" từ `GET /courses/{id}/rejections` (T103); tải lỗi thì ẩn.
- `INVALID_COURSE_STATUS` khi Duyệt/Từ chối = Admin khác đã xử lý: toast lỗi và nạp lại hàng đợi.

## Lý do
Giữ nguyên mẫu hiện có (form một cột, bảng tối đa 2 nút thao tác, modal một trường bắt buộc) và không đổi backend.

## Đánh đổi / hệ quả
`ConfirmDialog` có thêm vùng `children`. Hàng đợi sắp theo `updatedAt` tăng dần (Gửi duyệt/Gửi lại làm đổi cột này) thay vì lưu riêng thời điểm gửi duyệt; sửa nội dung khóa khi đang chờ duyệt cũng làm khóa xuống cuối hàng. Tên Instructor ở màn hình chi tiết lấy qua `GET /users` (đọc từng trang 100 dòng), lỗi tải thì bỏ qua tên.

## Bằng chứng
Không có.
