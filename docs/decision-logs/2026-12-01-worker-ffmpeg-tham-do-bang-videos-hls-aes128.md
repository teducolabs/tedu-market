---
date: 2026-12-01
status: Proposed
decided_on:
reconstructed: false
supersedes: []
superseded_by:
related: [FR-35, NFR-12, NFR-20, NFR-21, 2026-11-11-job-nen-hosted-service-voi-outbox-thay-hangfire.md, 2026-11-11-phat-video-hls-aes128-qua-api-va-nginx-xaccel.md]
cards: [T39]
---
# Worker ffmpeg thăm dò bảng videos, mỗi Video một khóa AES-128 và URI khóa tương đối

## Bối cảnh
T39 cần worker nền gọi ffmpeg tạo HLS AES-128. [Log job nền](2026-11-11-job-nen-hosted-service-voi-outbox-thay-hangfire.md) nói "mọi việc nền" dùng Outbox; `docs/` chưa chốt cách giới hạn song song, bố cục thư mục đầu ra, nơi khóa AES và URI khóa trong playlist.

## Các lựa chọn đã xem xét
- Đưa việc mã hóa vào Outbox (message mỗi lần upload): không chọn. `OutboxProcessor` chạy handler tuần tự trong một lô và giữ transaction khóa dòng suốt lúc chạy; một lần ffmpeg vài phút sẽ chặn email chào mừng và việc tạo Enrollment (NFR-02), đồng thời làm upload phải ghi thêm message.
- `BackgroundService` riêng thăm dò bảng `videos` (`Processing`), chạy song song có giới hạn bằng `Parallel.ForEachAsync`: được chọn. Bản thân `video_processing_status` là hàng đợi; Video còn `Processing` sau khi process chết tự được mã hóa lại.
- Thêm trạng thái trung gian/cột lease để nhiều instance không lấy trùng: không chọn; NFR-12 chốt 1 instance, tránh thêm cột và migration.
- Khóa AES dùng chung một khóa toàn hệ thống: không chọn; mỗi Video một khóa 16 byte ngẫu nhiên (`key.bin`) để lộ một khóa chỉ lộ một Video.
- Ghi URI khóa tuyệt đối vào playlist ngay bây giờ: không chọn; URL API phát chưa tồn tại (T56). Playlist ghi URI tương đối `key.bin`, T56 viết lại khi phục vụ manifest.
- Copy codec (`-c copy`) cho nhanh: không chọn; segment chỉ cắt ở keyframe nên không bảo đảm 2–4 giây (NFR-20). Mã hóa lại h264/aac với `-force_key_frames` mỗi 4 giây.

## Quyết định
Worker riêng thăm dò `videos` mỗi 5 giây, tối đa 2 ffmpeg song song (cấu hình `VideoEncoding:*`), đầu ra ở `{VideoStorage:RootPath}/hls/{guid}/` gồm `playlist.m3u8`, segment 4 giây và `key.bin` riêng mỗi Video; kết quả ghi bằng `UPDATE` có điều kiện.

## Lý do
FR-35 (xử lý nền, Lỗi không sập API), NFR-12 (giới hạn tiến trình song song, 1 instance), NFR-20 (segment ngắn), NFR-21 (khóa mã hóa, thư mục ngoài wwwroot); không làm chậm Outbox.

## Đánh đổi / hệ quả
- Không dùng chung cơ chế retry/backoff của Outbox: lỗi là `Failed` ngay, không tự thử lại (đúng [log lỗi ffmpeg](2026-11-11-ffmpeg-loi-thong-bao-va-nut-bao-loi-admin.md): thông báo lỗi + Báo lỗi video, không thử lại im lặng). Muốn mã hóa lại thì tải lên lại.
- Chạy 2 instance API sẽ mã hóa trùng; phải thêm lease trước khi mở rộng.
- Mã hóa lại h264 tốn CPU hơn copy; giới hạn song song và timeout 30 phút bù lại.
- Khóa nằm cùng thư mục với segment trên đĩa: an toàn nhờ thư mục ngoài wwwroot và chỉ phục vụ qua API (T56).
- Chưa có test với ffmpeg thật (ffmpeg chỉ có trong image `api`, không có trên máy dev/CI hiện tại); test dùng ffmpeg giả ở biên tiến trình, đúng conventions §5.

## Bằng chứng
Agent chọn tạm khi làm T39; chủ dự án chưa xác nhận.
