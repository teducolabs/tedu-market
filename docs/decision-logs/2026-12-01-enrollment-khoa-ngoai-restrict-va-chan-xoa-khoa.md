---
date: 2026-12-01
status: Proposed
decided_on:
reconstructed: false
supersedes: []
superseded_by:
related: [FR-15, NFR-04, Enrollment, 2026-11-27-khoa-hoc-truong-chu-khoa-va-rang-buoc-xoa.md]
cards: [T41]
---
# Enrollment: khóa ngoại RESTRICT, Khóa học của tôi đọc snapshot, chặn xóa khóa đã có Enrollment

## Bối cảnh
T41 tạo bảng `enrollments`. Log T26 giao cho T41 việc chặn xóa Khóa học đã có Enrollment (nếu không, xóa khóa làm mất quyền học của Học viên đã mua). Cũng cần chốt nội dung hiển thị của Khóa học của tôi và hình dạng API, vì PRD chỉ nói "thấy đúng danh sách khóa đã mua" (FR-15).

## Các lựa chọn đã xem xét
- Khóa ngoại CASCADE tới `courses`: loại, xóa khóa sẽ xóa Enrollment ngầm.
- Không có khóa ngoại, chỉ kiểm tra ở Handler: loại, race giữa xóa khóa và tạo Enrollment (T50) có thể để lại Enrollment mồ côi.
- Khóa ngoại RESTRICT tới `courses` và `users` cộng kiểm tra ở Handler (400 `COURSE_HAS_ENROLLMENT`): được chọn.
- Khóa học của tôi đọc bảng `courses` (bản mới nhất): loại, khóa chờ duyệt lại/bị từ chối sẽ lộ nội dung chưa duyệt, trái FR-16/`LastApprovedVersion`.
- Có `OrderId` trong Enrollment: hoãn, bảng Order chưa có; T50 thêm cột bằng migration.

## Quyết định
`enrollments` có unique `(student_id, course_id)`, FK RESTRICT tới `courses` và `users`; `GET /api/v1/my-courses` (policy Student, mảng không phân trang, mới ghi danh trước) đọc từ `last_approved_versions`; `DeleteCourse` hỏi `IEnrollmentReader.HasAnyForCourseAsync` và trả 400 `COURSE_HAS_ENROLLMENT`.

## Lý do
NFR-04 (Enrollment không trùng) bảo đảm bằng unique index ở DB; quyền học không phụ thuộc trạng thái khóa (log "khóa bị ẩn vẫn học được").

## Đánh đổi / hệ quả
Xóa người dùng Học viên đã có Enrollment sẽ bị DB từ chối (chưa có luồng xóa Học viên). Danh sách chưa phân trang: đủ cho số khóa một Học viên; thêm phân trang nếu cần. Module Course phụ thuộc đọc `Enrollment` (architecture §3 đã ghi chiều này cho Cart/Video).

## Bằng chứng
`backend/src/TeduMarket.Infrastructure/Persistence/Configurations/EnrollmentConfiguration.cs`, `EnrollmentDapperReader.cs`, `DeleteCourseCommandHandler.cs`.
