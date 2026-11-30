---
date: 2026-11-30
status: Proposed
decided_on:
reconstructed: false
supersedes: []
superseded_by:
related: [FR-20, FR-45, NFR-23, Lesson, PreviewLesson, 2026-11-27-bai-hoc-truong-thu-tu-va-api-xem-thu.md]
cards: [T34]
---
# Kéo thả Bài học bằng HTML5 gốc và màn hình Bài học riêng

## Bối cảnh
T34 cần kéo thả sắp xếp Bài học trong App quản trị (FR-20), nhưng Tech Stack chưa có thư viện kéo thả, còn `ux.md` chỉ nói "Bài học (thêm/sửa/xóa/sắp xếp...)" dưới mục Khóa học mà không chốt Bài học nằm trong form Khóa học hay ở màn hình riêng.

## Các lựa chọn đã xem xét
- Kéo thả bằng sự kiện HTML5 gốc (`draggable`, `onDragStart`/`onDrop`) kèm nút "Chuyển lên"/"Chuyển xuống" cho bàn phím: được chọn (agent đề xuất, cần xác nhận). Không thêm thư viện (6.16), nút bàn phím đáp ứng mục 6 của `ux.md` (mọi thao tác dùng được bằng bàn phím).
- Thư viện `@dnd-kit`: không chọn tạm; cho cảm ứng và hiệu ứng kéo tốt hơn nhưng thêm phụ thuộc ngoài Tech Stack. Đổi sang khi Instructor dùng máy cảm ứng (HTML5 drag không chạy trên đa số trình duyệt di động; AdminApp hiện chỉ cho màn hình ≥ 640 px).
- Bài học nằm ngay trong form Khóa học: không chọn, vì form có cơ chế hỏi rời trang chưa lưu còn Bài học lưu ngay từng thao tác, dễ gây hiểu nhầm.
- Màn hình riêng `/courses/:courseId/lessons`, vào từ nút "Bài học" ở cột thao tác của bảng Khóa học: được chọn (agent đề xuất, cần xác nhận).

## Quyết định
Màn hình `/courses/:courseId/lessons` liệt kê Bài học theo Thứ tự bài học, mỗi thao tác lưu ngay: thêm (cuối khóa), sửa Tiêu đề bài học ngay trên dòng, xóa qua modal xác nhận, bật/tắt Bài học xem thử, đổi thứ tự bằng kéo thả hoặc nút lên/xuống. Đổi thứ tự cập nhật màn hình ngay rồi gọi một lần `PUT .../lessons/order` với đủ Id; lỗi thì trả về thứ tự cũ kèm toast lỗi.

## Lý do
FR-20, FR-45, NFR-23 (Instructor không cần kiến thức kỹ thuật); 6.16 (không thêm thư viện ngoài Tech Stack khi chưa có log).

## Đánh đổi / hệ quả
- Kéo thả HTML5 không dùng được trên màn hình cảm ứng; nút lên/xuống là đường thay thế.
- Hai người sửa cùng khóa: gửi danh sách lệch thì API trả 400, Instructor thấy toast lỗi và phải mở lại màn hình.
- Upload Video và badge Trạng thái xử lý video của Bài học thuộc T40, chưa có trên màn hình này.

## Bằng chứng
`apps/admin-app/src/routes/lessons-page.tsx`, `lessons-page.test.tsx`, `e2e/admin-app-lessons.spec.ts`.
