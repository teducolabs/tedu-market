---
date: 2026-12-03
status: Proposed
decided_on:
reconstructed: false
supersedes: []
superseded_by:
related: [FR-34, FR-46, NFR-20]
cards: [T58]
---
# Dùng hls.js để phát HLS trên Web học viên

## Bối cảnh
Video là HLS AES-128 ([log](2026-11-11-phat-video-hls-aes128-qua-api-va-nginx-xaccel.md)). Chỉ Safari phát HLS bằng thẻ `video` gốc; Chrome và Firefox cần thư viện. T58 làm Trang học nên phải chọn cách phát. hls.js chưa có trong Tech Stack.

## Các lựa chọn đã xem xét
- Chỉ thẻ `video` gốc: không chọn, hỏng trên Chrome/Firefox (phần lớn Học viên).
- Thư viện player trọn gói (Video.js, Plyr): không chọn, thêm giao diện riêng lệch `docs/ux.md`; thẻ `video` gốc đã điều khiển được bằng bàn phím.
- hls.js (Apache-2.0) gắn vào thẻ `video` gốc, Safari dùng HLS gốc: được chọn (chủ dự án xác nhận trong phiên làm T58).

## Quyết định
Thêm `hls.js` vào `apps/student-web`, nạp bằng `import()` động chỉ khi trình duyệt không phát HLS gốc; giao diện điều khiển là `controls` gốc của trình duyệt.

## Lý do
NFR-20 (bắt đầu phát ≤ 3 giây): hls.js đọc playlist và segment ngắn qua token trong đường dẫn, không cần header. Nạp động để Safari và các trang khác không tải thêm mã.

## Đánh đổi / hệ quả
Thêm một phụ thuộc runtime (~500 KB, chỉ tải ở Trang học). Phải theo dõi cập nhật hls.js. Token phát hết hạn giữa chừng: player lỗi nghiêm trọng thì xin token mới đúng một lần, quá thì báo lỗi.

## Bằng chứng
`apps/student-web/package.json`, `apps/student-web/src/lib/learning/attach-hls.ts`.
