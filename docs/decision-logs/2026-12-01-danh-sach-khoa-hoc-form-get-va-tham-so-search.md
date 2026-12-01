---
date: 2026-12-01
status: Proposed
decided_on:
reconstructed: false
supersedes: []
superseded_by:
related: [FR-01, FR-44, NFR-03, NFR-11]
cards: [T36]
---
# Danh sách khóa học: form GET, tham số `search` ở URL trang, thumbnail `unoptimized`

## Bối cảnh
T36 dựng `/courses` render phía server (NFR-03, NFR-11) với lọc Category, sắp xếp, tìm kiếm, phân trang. Header (T09) đã dẫn tới `/courses?search=...`, trong khi API nhận Từ khóa tìm kiếm qua `q`. Host thumbnail (MinIO) khác nhau giữa các môi trường, còn một image Docker dùng cho cả staging và production.

## Các lựa chọn đã xem xét
- Bộ lọc là Client Component giữ state và gọi API từ trình duyệt: không chọn, mất SSR cho kết quả đã lọc, URL không chia sẻ được, thêm JavaScript.
- Bộ lọc là form `method="get"` gửi lên chính `/courses`, Server Component đọc query string: được chọn.
- Đổi tham số trang từ `search` sang `q` cho trùng API: không chọn, đụng test và liên kết của T09/T19 ngoài phạm vi thẻ; tham số của URL trang và của API là hai hợp đồng khác nhau.
- `next/image` tối ưu hóa có `remotePatterns`: không chọn, host MinIO chỉ biết lúc chạy, không cố định lúc build.
- `next/image` với `unoptimized`: được chọn, vẫn có lazy loading và kích thước cố định 16:9 (ux.md mục 8) mà không cần khai báo host.

## Quyết định
`/courses` (và `/` dùng chung màn hình) đọc `search`, `category`, `sort`, `page` từ URL, gọi `GET /courses` và `GET /categories` ở Server Component; trang `pageSize` 12; thumbnail dùng `next/image` `unoptimized`.

## Lý do
SSR đáp ứng NFR-11 và LCP (NFR-03); form GET chạy không cần JavaScript và cho phép chia sẻ, đánh dấu URL.

## Đánh đổi / hệ quả
- Mỗi lần đổi lọc là một lần tải trang (chưa có Áp dụng tự động khi đổi ô chọn).
- Thumbnail không được Next resize, ảnh tối đa 2 MB (T28) có thể nặng trên mobile; cân nhắc lại khi đo ở T73.
- Hai tên tham số (`search` ở trang, `q` ở API) cần nhớ khi sửa.

## Bằng chứng
Không có.
