---
date: 2026-12-03
status: Proposed
decided_on:
reconstructed: false
supersedes: []
superseded_by:
related: [FR-16, FR-35, FR-46, FR-49, FR-50]
cards: [T58]
---
# Trang học: endpoint `GET /courses/{courseId}/learning`, đường dẫn `/learn/[courseId]`

## Bối cảnh
Trang học cần danh sách Bài học kèm Trạng thái xử lý video cho Học viên, kể cả khi khóa bị ẩn hay chờ duyệt lại. `GET /courses/{slug}` chỉ trả khóa Đã đăng và không có trạng thái video; `GET /courses/{courseId}/lessons` chỉ cho Instructor/Admin; `playback-token` trả cùng `VIDEO_NOT_READY` cho cả Đang xử lý và Lỗi nên không phân biệt được.

## Các lựa chọn đã xem xét
- Mở `GET /courses/{courseId}/lessons` cho Học viên: không chọn, endpoint đó đọc bản đang sửa (không phải Bản đã duyệt gần nhất) và trộn quyền quản trị.
- Tách `VIDEO_NOT_READY` thành hai mã: không chọn, vẫn thiếu danh sách Bài học của Bản đã duyệt gần nhất khi khóa bị ẩn.
- Endpoint mới `GET /api/v1/courses/{courseId}/learning` (ẩn danh, quyền kiểm trong Handler) đọc Bản đã duyệt gần nhất: được chọn (chủ dự án xác nhận mở rộng backend trong T58).
- Đường dẫn Trang học `/courses/[slug]/learn`: không chọn, khóa bị ẩn không còn Slug công khai; dùng `courseId` ổn định hơn.

## Quyết định
Trả `{courseId, title, slug, hasEnrollment, lessons[{lessonId, lessonTitle, lessonOrder, isPreview, videoProcessingStatus, hasReportedVideoError}]}` từ Bản đã duyệt gần nhất; có Enrollment thì xem được mọi lúc, người khác chỉ khi khóa Đã đăng (còn lại 404). Web học viên dùng `/learn/[courseId]?lesson=<lessonId>`, không bắt đăng nhập ở `proxy.ts` để Khách vào Bài học xem thử. Bài học không xem thử mà người xem chưa có Enrollment hiện khối thông báo trong trang (Khách: nút Đăng nhập bằng Google; Học viên: "Bạn cần mua khóa học này để xem bài học" kèm link về Chi tiết khóa học) thay vì chuyển hướng như `docs/ux.md` nêu ban đầu.

## Lý do
FR-16, FR-49: Học viên học bản đã duyệt dù khóa bị ẩn. FR-35: phân biệt Đang xử lý và Lỗi. Quyền thật vẫn do `playback-token` kiểm (NFR-21), endpoint này chỉ trả thông tin hiển thị.

## Đánh đổi / hệ quả
Thêm endpoint công khai tiết lộ Tiêu đề bài học của khóa Đã đăng (đã công khai ở Chi tiết khóa học) và trạng thái video. Khối thông báo trong trang thay cho chuyển hướng nên `docs/ux.md` đã sửa theo. `hasReportedVideoError` tốn thêm một truy vấn cho mỗi Bài học Video lỗi của Học viên có Enrollment (thường rất ít).

## Bằng chứng
`backend/src/TeduMarket.Api/Video/VideoEndpoints.cs`, `GetLearningCourseQueryHandler`, `apps/student-web/src/app/learn/[courseId]/page.tsx`.
