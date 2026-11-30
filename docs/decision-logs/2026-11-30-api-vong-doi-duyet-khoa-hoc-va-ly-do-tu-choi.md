---
date: 2026-11-30
status: Proposed
decided_on:
reconstructed: false
supersedes: []
superseded_by:
related: [FR-21, FR-36, FR-49, FR-51]
cards: [T29, T103]
---
# API vòng đời duyệt khóa học và cách lưu Lý do từ chối

## Bối cảnh
T29 cần chuyển trạng thái Chưa đăng → Chờ duyệt (khóa học) → Đã đăng / Bị từ chối → Gửi lại. PRD chốt luật nghiệp vụ nhưng không chốt hình dạng API, giới hạn độ dài Lý do từ chối, cách lưu lý do và việc có lưu lịch sử các lần gửi/từ chối hay không.

## Các lựa chọn đã xem xét
- Một endpoint `PUT /courses/{id}/status` nhận trạng thái đích: không chọn, mỗi chuyển đổi có quyền và đầu vào khác nhau (từ chối cần lý do, duyệt chỉ Admin).
- Mỗi chuyển đổi một endpoint `POST` danh từ hóa: được chọn.
- Bảng `course_rejections` riêng cho lịch sử Lần từ chối: được chọn (thẻ T103, người dùng yêu cầu thêm).
- Chỉ lưu lý do mới nhất: không chọn vì mất lý do cũ khi Gửi lại.
- Cột `rejection_reason` trên `courses`: được chọn.

## Quyết định
- `POST /api/v1/courses/{courseId}/submission` (Gửi duyệt; Instructor chủ khóa hoặc Admin), `/resubmission` (Gửi lại; cùng quyền), `/approval` (Duyệt; chỉ Admin), `/rejection` (Từ chối, body `rejectionReason`; chỉ Admin). Trả `CourseDto` mới, có `rejectionReason`.
- Admin Gửi duyệt khóa thì khóa thành Đã đăng ngay (Admin đăng không cần duyệt); Instructor thì thành Chờ duyệt (khóa học).
- Gửi duyệt và Gửi lại đều cần ≥ 1 Bài học (lỗi `COURSE_HAS_NO_LESSON`, 400); sai trạng thái nguồn → `INVALID_COURSE_STATUS` (400).
- Lý do từ chối tối đa 1000 ký tự (PRD không nêu giới hạn), lý do hiện tại ở `courses.rejection_reason` (xóa khi Gửi lại hoặc Duyệt); mỗi lần Từ chối còn ghi thêm một dòng `course_rejections` (T103), không bao giờ xóa, xem qua `GET /courses/{courseId}/rejections`. Chưa lưu lịch sử các lần Gửi duyệt/Gửi lại.

## Lý do
Khớp mẫu endpoint hiện có của module Course; kiểm tra sở hữu và role ở Handler như NFR-08. Cột đơn giản đủ cho "Instructor xem được lý do" (FR-49).

## Đánh đổi / hệ quả
Lịch sử chỉ gồm các lần Từ chối, chưa có lần Gửi/Gửi lại. Giới hạn 1000 ký tự do agent chọn, chờ xác nhận.

## Bằng chứng
Không có.
