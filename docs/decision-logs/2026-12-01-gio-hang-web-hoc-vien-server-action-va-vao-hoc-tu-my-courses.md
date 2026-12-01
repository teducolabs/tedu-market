---
date: 2026-12-01
status: Proposed
decided_on:
reconstructed: false
supersedes: []
superseded_by:
related: [FR-06, FR-07, FR-29, FR-30, NFR-06, Cart, 2026-12-01-gio-hang-luu-ma-coupon-va-tinh-gia-moi-lan-doc.md]
cards: [T44]
---
# Web học viên: thao tác Giỏ hàng qua Server Action, nút Vào học dựa trên Khóa học của tôi

## Bối cảnh
Token nằm trong cookie phiên httpOnly đã mã hóa, chỉ phía server đọc được (NFR-06, log T19), nên trình duyệt không tự gọi API Giỏ hàng kèm Bearer được. Cũng chưa có API "khóa này đã có Enrollment chưa" cho Chi tiết khóa học (FR-30), và Trang học theo khóa chưa có (thẻ Phase 7).

## Các lựa chọn đã xem xét
- Client component gọi API trực tiếp bằng token: loại, phải đưa token ra JS (trái NFR-06).
- Route handler `/api/cart/*` làm proxy: loại, thêm một lớp HTTP chỉ để chuyển tiếp, Server Action đã đủ.
- Thêm endpoint `GET /courses/{id}/ownership` ở backend: loại ở T44 (ngoài phạm vi, đổi contract API); dùng `GET /my-courses` có sẵn (T41) và lọc theo `courseId`.
- Server Action gọi `packages/api-client` với `Authorization` lấy từ cookie phiên, `revalidatePath('/', 'layout')` sau mỗi thay đổi: được chọn.
- Vào học trỏ tới Trang học của khóa: chưa có route; trỏ `/my-courses` (Khóa học của tôi).

## Quyết định
Mọi thay đổi Giỏ hàng đi qua Server Action (`lib/cart/cart-actions.ts`), token chỉ đọc ở server (`lib/session/authorized-request.ts`). Số khóa trên header và Giỏ hàng đọc ở Server Component. Chi tiết khóa học xác định Vào học bằng `GET /my-courses`; nút Vào học dẫn tới `/my-courses` cho tới khi có Trang học.

## Lý do
Giữ NFR-06 (không token ở trình duyệt), dùng đúng `packages/api-client`, không đổi backend.

## Đánh đổi / hệ quả
- Mỗi lần mở Chi tiết khóa học khi đã đăng nhập, và mỗi trang khi đã đăng nhập (header đếm giỏ), thêm 1 request API; chấp nhận ở quy mô hiện tại, tối ưu (endpoint nhẹ hơn) nếu thành vấn đề.
- Lỗi tải `GET /my-courses` được coi là chưa mua (hiện Thêm vào giỏ); API vẫn chặn khóa đã mua nên không mua trùng được.
- Thẻ Trang học phải đổi đích của nút Vào học thành đường dẫn của khóa.

## Bằng chứng
`apps/student-web/src/lib/cart/cart-actions.ts`, `lib/session/authorized-request.ts`, `lib/courses/fetch-enrollment.ts`, `components/cart/*`.
