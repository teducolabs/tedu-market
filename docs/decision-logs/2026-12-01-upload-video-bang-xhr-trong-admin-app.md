---
date: 2026-12-01
status: Proposed
decided_on:
reconstructed: false
supersedes: []
superseded_by:
related: [FR-35, NFR-23, 2026-12-01-upload-video-thao-request-tho-va-thay-video.md]
cards: [T40]
---
# App quản trị upload Video bằng XMLHttpRequest, không qua hàm fetch của api-client

## Bối cảnh
T40 cần thanh tiến độ % và nút Hủy khi upload mp4 ≤ 1 GB. Client sinh trong `packages/api-client` dùng `fetch`, không báo tiến độ upload; conventions 6.5 yêu cầu gọi backend qua `packages/api-client`.

## Các lựa chọn đã xem xét
- `fetch` qua client sinh: không chọn; không có tiến độ.
- `XMLHttpRequest` trong `lib/videos/video-api.ts`: được chọn; lấy `baseUrl` và token từ cấu hình chung của client (`getApiRequestContext`), URL và kiểu trả về theo `openapi.json` (T38).
- Thêm thư viện upload: không chọn; vượt Tech Stack (6.16).

## Quyết định
Chỉ lời gọi `PUT .../video` dùng XHR; `GET .../video` (đọc trạng thái) vẫn qua client sinh.

## Lý do
Tiến độ % và Hủy là yêu cầu của thẻ và ux.md; XHR là cách chuẩn của trình duyệt cho tiến độ upload.

## Đánh đổi / hệ quả
Một chỗ gọi API ngoài client sinh, phải giữ URL khớp `openapi.json` bằng tay. Upload không resume (architecture §7).

## Bằng chứng
Agent chọn tạm khi làm T40; chủ dự án chưa xác nhận.
