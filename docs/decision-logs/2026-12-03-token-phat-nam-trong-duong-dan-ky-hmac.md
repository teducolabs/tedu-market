---
date: 2026-12-03
status: Proposed
decided_on:
reconstructed: false
supersedes: []
superseded_by:
related: [FR-16, FR-34, FR-46, NFR-20, NFR-21]
cards: [T56]
---
# Token phát đặt trong đường dẫn, ký HMAC, kiểm tra không truy vấn DB

## Bối cảnh
[Log phát video HLS](2026-11-11-phat-video-hls-aes128-qua-api-va-nginx-xaccel.md) đã chọn API cấp token phát ngắn hạn rồi Nginx phục vụ file qua X-Accel-Redirect, nhưng chưa chốt dạng token, nơi đặt token và cách xử lý khóa AES. T56 phải chốt để player HLS tải được playlist, khóa và hàng trăm segment mà mỗi request không tốn truy vấn DB (NFR-20, 500 người đồng thời).

## Các lựa chọn đã xem xét
- Token trong header `Authorization` cho mọi request HLS: không chọn, player gắn header cho mọi request cần cấu hình riêng ở hls.js và không dùng được với thẻ `video` gốc của Safari.
- Token trong query string (`?token=`): không chọn, URI tương đối trong playlist (`segment00000.ts`, `key.bin`) không thừa kế query nên phải viết lại playlist cho mỗi request.
- Token đặt trong đường dẫn `/api/v1/video-playback/{token}/{fileName}`: được chọn, playlist do ffmpeg sinh giữ nguyên URI tương đối, vẫn đúng thư mục token nên không cần viết lại playlist.
- Token lưu DB, tra DB mỗi request: không chọn, thêm 1 truy vấn cho mỗi segment.
- Token tự chứa `{thư-mục-HLS}.{hạn}` ký HMAC-SHA256 bằng `VideoPlayback:SigningKey`: được chọn, kiểm tra chỉ tính lại chữ ký.

## Quyết định
Token phát là `base64url(thư-mục-HLS.hạn-unix).base64url(HMAC)`, hạn mặc định 4 giờ, nằm trong đường dẫn; endpoint file cho ẩn danh và chỉ cho phép `playlist.m3u8`, `segmentNNNNN.ts`, `key.bin` của đúng thư mục trong token. Khóa AES cũng đi qua API bằng token đó (`Cache-Control: no-store`), không viết lại playlist. Khi `VideoPlayback:AccelRedirectPrefix` có giá trị API trả X-Accel-Redirect, không thì tự stream file (dev, test).

## Lý do
NFR-21: không token hợp lệ thì không tải được file, kể cả khi biết URL. NFR-20: mỗi segment chỉ tốn một lần tính HMAC. Playlist giữ nguyên nên không thêm bước xử lý nào trong đường nóng.

## Đánh đổi / hệ quả
Token nằm trong URL nên có thể xuất hiện trong access log của Nginx và API; chia sẻ được đến khi hết hạn (đã nêu ở log gốc). Thu hồi Enrollment không vô hiệu token đã cấp trước đó, tối đa 4 giờ. Xem hết Bài học dài hơn 4 giờ thì phải xin token mới (player xin lại khi gặp 403, việc của T58). Hạn token quá ngắn làm gián đoạn xem, quá dài kéo dài rủi ro lộ; 4 giờ là đề xuất, cần chủ dự án xác nhận. Khách không đủ quyền nhận 403 chứ không phải 401 vì hệ thống chưa có exception riêng cho 401; UI phân biệt bằng việc đã đăng nhập hay chưa.
