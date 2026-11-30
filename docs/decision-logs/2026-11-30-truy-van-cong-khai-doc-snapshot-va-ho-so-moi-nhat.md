---
date: 2026-11-30
status: Proposed
decided_on:
reconstructed: false
supersedes: []
superseded_by:
related: [FR-01, FR-02, FR-18, FR-22, FR-43, NFR-01]
cards: [T31]
---
# Truy vấn công khai: đọc snapshot, Hồ sơ Instructor luôn bản mới nhất, sắp xếp ngày theo ngày tạo

## Bối cảnh
T31 làm danh sách `GET /api/v1/courses` và Chi tiết khóa học `GET /api/v1/courses/{slug}` cho Khách. Cần chốt: đọc nội dung khóa từ đâu, Hồ sơ Instructor có đi qua `LastApprovedVersion` không (thẻ ghi "cần xác nhận bằng decision log"), "sắp xếp theo ngày" là ngày nào, và lọc/sắp xếp theo giá trị nằm trong snapshot JSONB thì index ra sao.

## Các lựa chọn đã xem xét
- Đọc thông tin khóa từ bảng `courses`: không chọn, Instructor sửa khóa Đã đăng thì bản làm việc đổi ngay trong khi khóa phải rời danh sách và [bản công khai giữ nội dung cũ](2026-11-30-snapshot-ban-duyet-lam-moi-khi-admin-sua.md).
- Đưa Hồ sơ Instructor vào snapshot: không chọn, sửa hồ sơ sẽ đòi duyệt lại mọi khóa của Instructor, trái FR-18, FR-43 (thông tin mới hiển thị trên các khóa của họ).
- Đọc nội dung khóa từ snapshot (chỉ khi `courses.status = 'Published'`), Hồ sơ Instructor đọc bản mới nhất từ `instructor_profiles`: được chọn.
- Sắp xếp "ngày" theo `last_approved_versions.approved_at`: không chọn, Admin sửa khóa Đã đăng làm mới snapshot nên khóa cũ nhảy lên đầu danh sách.
- Sắp xếp "ngày" theo `courses.created_at` (mới nhất trước), mặc định khi không truyền `sort`: được chọn, ổn định, có index riêng, không cần thêm cột `published_at`.
- Thêm cột denormalize (`category_id`, `price`, `slug`) vào `last_approved_versions`: không chọn, hai nơi giữ cùng một giá trị. Chọn index trên biểu thức JSONB.

## Quyết định
- Danh sách và chi tiết đọc từ snapshot của khóa `Published` (một câu SQL Dapper mỗi loại, JOIN `categories` và `instructor_profiles`); Hồ sơ Instructor (Tên hiển thị, Giới thiệu, Ảnh đại diện) lấy bản mới nhất, không qua `LastApprovedVersion`.
- `sort` ∈ `newest` (mặc định, `created_at` giảm dần), `priceAsc`, `priceDesc`; `pageSize` mặc định 12, tối đa 50.
- Migration `AddPublishedCourseIndexes`: index một phần `ix_courses_published_created_at` (`WHERE status = 'Published'`) và 3 index biểu thức trên snapshot (`categoryId`, `price`, `slug`).
- Output Cache tag `catalog` (60 giây, vary theo query); `PUT /instructor-profiles/{id}` xóa tag này để hồ sơ mới hiện ngay.

## Lý do
NFR-01 (p95 ≤ 300 ms ở 100 request/giây): một câu SQL, có index, có cache. FR-22 và [log khóa chờ duyệt lại không công khai](2026-11-11-khoa-cho-duyet-lai-khong-cong-khai.md): bản công khai chỉ đổi khi Admin duyệt hoặc Admin sửa. FR-18, FR-43: hồ sơ không thuộc nội dung cần duyệt lại.

## Đánh đổi / hệ quả
- Khóa Admin tạo rồi sửa vẫn xếp theo ngày tạo, không theo ngày đăng.
- Nếu Category của bản đã duyệt bị xóa sau khi Instructor đổi khóa sang Category khác (khóa đang chờ duyệt lại), tên Category trả về chuỗi rỗng cho tới khi Admin duyệt lại; chưa chặn việc xóa này.
- Index biểu thức không nằm trong mô hình EF Core, chỉ có trong migration (SQL thô); đổi cấu trúc snapshot phải đổi cả index.
- Hồ sơ Instructor đọc bản mới nhất nên có thể khác thời điểm Admin duyệt khóa (chủ ý).

## Bằng chứng
Không có.
