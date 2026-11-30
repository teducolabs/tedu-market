---
date: 2026-11-30
status: Proposed
decided_on:
reconstructed: false
supersedes: []
superseded_by:
related: [FR-44, NFR-01, NFR-17]
cards: [T32]
---
# Tìm kiếm full-text: cột sinh trên snapshot, `unaccent` bọc IMMUTABLE, cấu hình `simple`

## Bối cảnh
[Log full-text PostgreSQL](2026-11-11-tim-kiem-fulltext-postgresql.md) đã chọn full-text search của PostgreSQL nhưng để ngỏ chất lượng tiếng Việt (PRD Q-27). T32 phải chốt: tìm trên dữ liệu nào, cấu hình text search, cách bỏ dấu, kiểu truy vấn, và index.

## Các lựa chọn đã xem xét
- Tìm trên bảng `courses`/`lessons`: không chọn, bản làm việc có thể đã khác bản công khai (xem [log truy vấn công khai](2026-11-30-truy-van-cong-khai-doc-snapshot-va-ho-so-moi-nhat.md)); khóa chờ duyệt lại sẽ lộ nội dung chưa duyệt qua kết quả tìm.
- Cột `tsvector` thường cập nhật bằng trigger hoặc code: không chọn, dễ lệch snapshot. Chọn cột sinh (`GENERATED ALWAYS ... STORED`) trên `last_approved_versions`, snapshot đổi thì vector tự đổi.
- Index biểu thức GIN thay cột: không chọn, thẻ yêu cầu cột search vector và truy vấn phải lặp lại nguyên biểu thức.
- Dùng `unaccent()` trực tiếp: không được, hàm chỉ `STABLE` nên bị chặn trong cột sinh. Chọn hàm bọc `f_unaccent` khai báo `IMMUTABLE` với từ điển `public.unaccent` cố định (cách phổ biến, an toàn khi từ điển không đổi).
- Cấu hình `vietnamese`/từ điển tách từ ngoài: không chọn, thêm extension ngoài PostgreSQL có sẵn. Chọn cấu hình `simple` (tách theo khoảng trắng, hạ chữ thường, không stemming), phù hợp tiếng Việt vì từ đã tách bằng khoảng trắng.
- `plainto_tsquery`/`to_tsquery`: không chọn (`to_tsquery` ném lỗi với cú pháp sai). Chọn `websearch_to_tsquery`, không bao giờ lỗi cú pháp với chuỗi người dùng gõ.
- Khớp tiền tố (`gõ "lap"` ra "Lập trình") và xếp hạng `ts_rank`: không làm ở T32, ngoài acceptance criteria; làm ở T80, đổi `websearch_to_tsquery` sang `to_tsquery` từ khóa đã tách ([log T80](2026-11-30-tim-kiem-tien-to-va-xep-hang-lien-quan.md)).

## Quyết định
- Văn bản tìm = Tiêu đề khóa học + Mô tả khóa học + Tiêu đề bài học của `LastApprovedVersion` (`course_search_text`). "Nội dung khóa" trong thẻ hiểu là tiêu đề bài học vì khóa chưa có nội dung văn bản nào khác.
- Cột sinh `last_approved_versions.search_vector` = `to_tsvector('simple', f_unaccent(course_search_text(snapshot)))`, index GIN.
- Truy vấn `search_vector @@ websearch_to_tsquery('simple', f_unaccent(@SearchText))` trong cùng câu SQL danh sách và đếm của T31; `SearchText` luôn là tham số, tối đa 200 ký tự.
- Tham số công khai là `q` trên `GET /api/v1/courses`.

## Lý do
FR-44: gõ không dấu vẫn khớp, chỉ tìm khóa đã đăng. NFR-01: GIN trên cột sinh, cùng một câu SQL với lọc/sắp xếp. Chỉ dùng PostgreSQL 18 có sẵn (module contrib `unaccent`), không thêm hạ tầng.

## Đánh đổi / hệ quả
- Gõ dở từ không khớp (không tiền tố); gõ "lap trinh" khớp mọi khóa chứa cả hai từ ở bất kỳ vị trí nào.
- Mô hình EF Core không biết cột `search_vector`, hàm và extension; đổi cấu trúc snapshot phải đổi `course_search_text` bằng migration mới.
- Image PostgreSQL production phải có module contrib `unaccent` (image chính thức có sẵn); migration tự `CREATE EXTENSION IF NOT EXISTS`, cần quyền tạo extension.
- Thêm cột sinh khiến migration ghi lại mọi dòng `last_approved_versions` một lần (bảng nhỏ, nhiều nhất một dòng mỗi khóa).

## Bằng chứng
Không có.
