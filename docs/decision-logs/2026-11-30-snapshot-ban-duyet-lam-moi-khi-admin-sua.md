---
date: 2026-11-30
status: Proposed
decided_on:
reconstructed: false
supersedes: []
superseded_by:
related: [FR-22, FR-36, FR-49, NFR-01]
cards: [T30]
---
# Snapshot Bản đã duyệt gần nhất: nội dung, thời điểm ghi và việc xóa thumbnail cũ

## Bối cảnh
[Log snapshot JSONB](2026-11-11-luu-ban-duyet-gan-nhat-bang-snapshot-jsonb.md) chốt lưu `LastApprovedVersion` bằng snapshot JSONB nhưng chưa nói snapshot chứa gì, ghi khi nào, và Admin sửa khóa Đã đăng (không cần duyệt, FR-22) thì bản công khai theo kịp bằng cách nào.

## Các lựa chọn đã xem xét
- Chỉ ghi snapshot khi Admin bấm Duyệt: không chọn, khóa Admin đăng thẳng (FR-36) và khóa Admin sửa không bao giờ có hoặc có bản cũ, bản công khai lệch với thứ Admin vừa đăng.
- Ghi snapshot mỗi lần Duyệt, Admin Gửi duyệt (đăng thẳng) và mỗi lần Admin sửa khóa Đã đăng; Instructor sửa khóa Đã đăng thì chỉ đưa khóa về Chờ duyệt (khóa học), giữ snapshot cũ: được chọn.
- Chuyển việc ghi snapshot vào Mediator pipeline behavior: không chọn, DTO trả về đã dựng trước khi behavior chạy nên `status` sai.

## Quyết định
- Snapshot (`last_approved_versions.snapshot`, jsonb, mỗi khóa tối đa 1 dòng, khóa chính `course_id`, xóa theo khóa) gồm: `courseId`, `instructorProfileId`, `categoryId`, `title`, `slug`, `description`, `price`, `thumbnailKey` và danh sách Bài học `{lessonId, lessonTitle, lessonOrder, isPreview}` theo thứ tự. Video gắn vào snapshot ở thẻ video (T38+).
- `CourseVersioning` (Application) ghi/làm mới snapshot trong cùng lần lưu với thay đổi khóa.
- Sửa nội dung khóa (thông tin, thumbnail, Bài học: thêm/sửa/xóa/sắp xếp/xem thử) khi khóa Đã đăng: Admin → snapshot làm mới; Instructor → khóa về Chờ duyệt, snapshot giữ nguyên. Khóa ở trạng thái khác: không đổi gì.
- Thumbnail cũ bị thay thì chỉ xóa khỏi MinIO khi snapshot không còn dùng nó; ảnh còn trong snapshot được giữ lại (bản công khai vẫn hiển thị).
- Mọi endpoint đổi nội dung khóa, Gửi duyệt, Duyệt, xóa khóa xóa Output Cache tag `catalog`.

## Lý do
Bản công khai và Học viên đã mua đọc đúng một nơi (NFR-01, FR-22); Admin sửa không cần duyệt nên bản công khai phải theo ngay.

## Đánh đổi / hệ quả
- Ảnh thumbnail thay lúc khóa đang chờ duyệt không bị xóa khi thay; sau khi duyệt, ảnh cũ trong snapshot cũ thành ảnh mồ côi trong MinIO (chưa có job dọn, cần thẻ).
- Ghi snapshot kéo theo đọc toàn bộ Bài học của khóa mỗi lần Admin sửa khóa Đã đăng.
- Cùng lúc sửa khóa Đã đăng, Instructor nhận lại khóa ở `PendingApproval`; khóa `Rejected` do Instructor sửa vẫn `Rejected` (chỉ Gửi lại mới đổi).

## Bằng chứng
Không có.
