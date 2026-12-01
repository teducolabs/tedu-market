---
date: 2026-12-01
status: Proposed
decided_on:
reconstructed: false
supersedes: []
superseded_by:
related: [FR-02, NFR-11]
cards: [T37]
---
# Chi tiết khóa học: giữ Skeleton (`loading.tsx`), chấp nhận trạng thái HTTP 200 cho trang không tìm thấy

## Bối cảnh
ux.md mục 3 yêu cầu Skeleton khối thông tin cho Chi tiết khóa học và trang không tìm thấy khi Slug không có hoặc khóa chưa Đã đăng. Next.js stream phản hồi ngay khi có `loading.tsx`, nên khi `notFound()` chạy thì trạng thái HTTP đã gửi là 200.

## Các lựa chọn đã xem xét
- Bỏ `loading.tsx` để `notFound()` trả đúng 404: không chọn, mất Skeleton theo ux.md.
- Giữ `loading.tsx`, trang không tìm thấy trả 200 kèm `<meta name="robots" content="noindex">` do Next tự chèn: được chọn.

## Quyết định
Giữ `app/courses/[slug]/loading.tsx`; trang không tìm thấy chấp nhận trạng thái 200 có `noindex`.

## Lý do
Giữ đúng ux.md; `noindex` ngăn công cụ tìm kiếm lập chỉ mục trang rỗng, đủ cho NFR-11.

## Đánh đổi / hệ quả
- Công cụ giám sát chỉ nhìn mã HTTP sẽ không thấy 404; có thể được coi là soft 404 trong Search Console. Cân nhắc lại khi đo Lighthouse/SEO ở T73.

## Bằng chứng
e2e `student-web-course-detail.spec.ts` (`shows the not-found page...`).
