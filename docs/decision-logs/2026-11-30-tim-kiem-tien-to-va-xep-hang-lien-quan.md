---
date: 2026-11-30
status: Proposed
decided_on:
reconstructed: false
supersedes: []
superseded_by:
related: [FR-44, NFR-01]
cards: [T80]
---
# Tìm kiếm: khớp tiền tố từng từ, bỏ cú pháp `websearch`, xếp hạng `ts_rank`

## Bối cảnh
[Log T32](2026-11-30-tim-kiem-fulltext-unaccent-tren-snapshot.md) dùng `websearch_to_tsquery` (khớp nguyên từ) và để lại hai việc: gõ dở từ chưa khớp, kết quả chưa xếp theo độ liên quan. `websearch_to_tsquery` không hỗ trợ tiền tố (`:*`), nên đổi cách dựng truy vấn.

## Các lựa chọn đã xem xét
- Giữ `websearch_to_tsquery` và nối thêm `:*` vào chuỗi: không được, hàm không nhận cú pháp tiền tố.
- `to_tsquery` với chuỗi người dùng gõ nguyên văn: không chọn, cú pháp sai ném lỗi, ký tự đặc biệt đổi nghĩa truy vấn.
- `ILIKE '%...%'` trên văn bản bỏ dấu: không chọn, chủ dự án đã loại ở [log full-text](2026-11-11-tim-kiem-fulltext-postgresql.md).
- Application tách từ (chỉ chữ và số Unicode, chuẩn hóa NFC), nối AND, mỗi từ thêm `:*`, truyền vào `to_tsquery('simple', f_unaccent(@SearchQuery))`: được chọn. Chuỗi chỉ gồm từ chữ/số nên không mang được cú pháp `tsquery`.
- Trọng số theo vùng (`setweight` tiêu đề > mô tả): không làm, phải đổi cột sinh; `ts_rank` mặc định đủ cho giai đoạn này.

## Quyết định
- `PublishedCourseSearch.ToPrefixQuery` biến Từ khóa tìm kiếm thành `"lập:* & trì:*"`; không nhập gì → không tìm; nhập nhưng không có từ nào (`"!!!"`) → không khớp khóa nào.
- Thêm `sort=relevance` (`ts_rank` giảm dần, rồi ngày tạo, rồi `course_id`); là mặc định khi có `q` mà không truyền `sort`; không có `q` thì `relevance` hoạt động như `newest`.
- Không đổi migration: index GIN trên `search_vector` phục vụ được khớp tiền tố.

## Lý do
FR-44 và trải nghiệm ô tìm kiếm (T36) cần khớp khi đang gõ. Từ khóa vẫn luôn là tham số, không nối chuỗi SQL.

## Đánh đổi / hệ quả
- Mất cú pháp `websearch` (dấu nháy cụm từ, `OR`, `-` loại từ): chữ trong các ký hiệu đó bị coi như từ thường, ví dụ `a OR b` đòi cả ba từ `a`, `or`, `b`.
- Từ ngắn (1 chữ) khớp tiền tố rất rộng; `ts_rank` mặc định chưa phân biệt tiêu đề với mô tả.
- Khớp tiền tố làm GIN quét nhiều hơn khớp nguyên từ; chưa đo, thuộc T74 (NFR-01).

## Bằng chứng
Không có.
