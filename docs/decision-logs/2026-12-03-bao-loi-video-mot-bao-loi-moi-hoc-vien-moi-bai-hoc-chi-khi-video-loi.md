---
date: 2026-12-03
status: Proposed
decided_on:
reconstructed: false
supersedes: []
superseded_by:
related: [FR-35, FR-50, 2026-11-11-ffmpeg-loi-thong-bao-va-nut-bao-loi-admin.md]
cards: [T57]
---
# Báo lỗi video: mỗi Học viên một Báo lỗi cho mỗi Bài học, chỉ gửi được khi Video lỗi

## Bối cảnh
[Log ffmpeg lỗi](2026-11-11-ffmpeg-loi-thong-bao-va-nut-bao-loi-admin.md) chốt Học viên thấy nút Gửi báo lỗi khi ffmpeg lỗi và Admin nhận ở màn hình Báo lỗi video, nhưng chưa chốt: gửi nhiều lần thì sao, API có chặn gửi khi Video không lỗi không, và bản ghi gắn với gì. T57 phải chọn.

## Các lựa chọn đã xem xét
- Cho gửi mọi lúc, mỗi lần một bản ghi: không chọn, Học viên bấm lặp tạo nhiều dòng trùng cho Admin.
- Một Báo lỗi cho mỗi cặp (Học viên, Bài học), gửi lại trả bản đã có: được chọn; khớp UX "nút đổi thành Đã gửi báo lỗi (khóa)".
- Gắn Báo lỗi với `VideoId`: không chọn, `Video` giữ `VideoId` khi tải lại nên không tách được lần lỗi cũ và mới; gắn với Bài học đơn giản hơn và Admin cần biết Bài học.
- Chỉ nhận khi `VideoProcessingStatus` = `Failed`: được chọn, đúng định nghĩa glossary (video lỗi xử lý ffmpeg) và UX (nút chỉ hiện khi Lỗi); trạng thái khác trả 400 `VIDEO_NOT_FAILED`.

## Quyết định
`POST /api/v1/courses/{courseId}/lessons/{lessonId}/video-error-reports` (policy `Student`, Handler kiểm Enrollment của khóa, Bài học thuộc khóa, Video đang `Failed`). Bảng `video_error_reports` có unique `(student_id, lesson_id)`; gửi lại trả bản đã có, không tạo mới. `GET /api/v1/video-error-reports` (policy `Admin`) phân trang, mới nhất trước, kèm Bài học, Khóa học, email Học viên và `VideoProcessingStatus` hiện tại của Video.

## Lý do
Giữ danh sách của Admin gọn, khớp UX đã chốt, và không để Học viên gửi báo lỗi cho video đang chạy bình thường.

## Đánh đổi / hệ quả
Báo lỗi không có trạng thái "đã xử lý" nên Admin chưa đánh dấu được (PRD chưa yêu cầu; nếu cần thì tạo thẻ riêng). Sau khi Instructor tải lại Video và Video lỗi lần nữa, Học viên đã báo trước đó không báo lại được; Admin vẫn thấy báo lỗi cũ với trạng thái Video hiện tại. Học viên chưa biết mình đã báo từ phiên trước trừ khi bấm gửi lại (API trả bản đã có); T58 dùng điều này để khóa nút.
