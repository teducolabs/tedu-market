---
date: 2026-12-01
status: Proposed
decided_on:
reconstructed: false
supersedes: []
superseded_by:
related: [FR-35, NFR-21, NFR-23, 2026-11-11-upload-video-mp4-1gb-worker-ffmpeg-nen.md, 2026-11-11-phat-video-hls-aes128-qua-api-va-nginx-xaccel.md]
cards: [T38]
---
# Upload Video: thân request là chính file mp4, mỗi Bài học một Video, tải lại thì thay

## Bối cảnh
T38 cần endpoint nhận mp4 ≤ 1 GB, kiểm tra đuôi và magic bytes, đặt tên file bằng GUID và tạo Video ở trạng thái đang xử lý. `docs/` chưa chốt dạng request, quan hệ Bài học–Video, tên giá trị trạng thái và nơi lưu file gốc.

## Các lựa chọn đã xem xét
- `multipart/form-data` với `IFormFile`: không chọn; ASP.NET đệm cả file ra đĩa tạm trước khi Handler chạy (ghi 1 GB hai lần) và phải nâng thêm giới hạn form.
- Thân request là chính file (`PUT .../video?fileName=bai-1.mp4`): được chọn; Handler đọc luồng, kiểm tra 8 byte đầu rồi ghi thẳng xuống đĩa, đếm byte để chặn quá 1 GB dù header `Content-Length` bị khai sai hoặc gửi chunked.
- Nhiều Video mỗi Bài học: không chọn; PRD chỉ mô tả một video cho một Lesson, unique index `ux_videos_lesson_id`.
- Tải lại khi đã có Video: từ chối (409) hoặc thay; chọn thay, giữ `VideoId`, quay về đang xử lý và xóa file cũ sau khi lưu thành công.
- Giá trị `VideoProcessingStatus` (glossary chỉ mô tả "đang xử lý, sẵn sàng, lỗi"): `Processing`, `Ready`, `Failed`, lưu dạng chuỗi như `CourseStatus`.

## Quyết định
`PUT /api/v1/courses/{courseId}/lessons/{lessonId}/video?fileName=` nhận mp4 trong thân request, mỗi Bài học một Video, tải lại thì thay; file gốc lưu ở `{VideoStorage:RootPath}/sources/{guid}.mp4`.

## Lý do
FR-35 và NFR-21 (file ngoài wwwroot, tên không lấy từ người dùng); tránh đệm 1 GB hai lần trên một VPS (NFR-12); kiểm tra dung lượng bằng đếm byte vì `Content-Length` không đáng tin.

## Đánh đổi / hệ quả
- Giới hạn thân request của Kestrel nâng riêng cho endpoint này (1 GB + 1 MB, phần vượt do Handler từ chối bằng `VIDEO_TOO_LARGE`); Nginx phía trước phải đặt `client_max_body_size` tương ứng (`docs/deploy.md`).
- Không resume (NFR-23, đã ghi nhận ở architecture §7).
- Admin app (T40) gửi `File` trực tiếp bằng XHR nên vẫn có tiến độ %.
- Xóa Bài học xóa dòng Video (FK CASCADE) nhưng file gốc còn lại trên đĩa; dọn file mồ côi thuộc worker ffmpeg (T39).

## Bằng chứng
Agent chọn tạm khi làm T38; chủ dự án chưa xác nhận.
