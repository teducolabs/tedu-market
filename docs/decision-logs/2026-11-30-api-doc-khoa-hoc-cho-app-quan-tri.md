---
date: 2026-11-30
status: Proposed
decided_on:
reconstructed: false
supersedes: []
superseded_by:
related: [FR-19, FR-22, NFR-08, Course]
cards: [T33]
---
# API đọc Khóa học cho App quản trị nằm trong T33

## Bối cảnh
T33 cần danh sách Khóa học theo vai trò (Instructor chỉ thấy khóa của mình, mọi trạng thái) và nạp lại một khóa vào form sửa. Backend chưa có endpoint nào: `GET /courses` và `GET /courses/{slug}` (T31) chỉ trả khóa Đã đăng từ Bản đã duyệt gần nhất. Mô tả thẻ T33 không liệt kê API; các thẻ T26-T32 không có đọc quản trị.

## Các lựa chọn đã xem xét
- Thêm 2 endpoint đọc vào T33 rồi làm UI: được chọn (người dùng xác nhận trong phiên).
- Tách thẻ backend mới, T33 chờ: không chọn vì chặn UI không cần thiết, hai endpoint rất nhỏ.
- UI trước với dữ liệu giả: không chọn vì không đạt DoD (không có integration thật).
- Mở rộng `GET /courses` bằng tham số cho quản trị: không chọn vì endpoint đó công khai, có Output Cache và đọc snapshot; trộn quyền vào đó dễ lộ khóa chưa đăng.
- Danh sách tại `GET /courses/managed`: không chọn vì trùng đường dẫn với Slug "managed".

## Quyết định
Thêm `GET /api/v1/managed-courses?pageNumber=&pageSize=&status=&q=&sort=` (Admin: mọi khóa; Instructor: khóa của Hồ sơ Instructor mình; mọi trạng thái; lọc theo trạng thái và Tiêu đề khóa học, sắp xếp theo cột, mặc định mới tạo trước, 20 dòng, tối đa 50) và `GET /api/v1/courses/{courseId}` (Admin hoặc Instructor sở hữu, trả `CourseDto`), đọc từ bảng `courses` (bản mới nhất, không phải snapshot).

## Lý do
NFR-08: quyền sở hữu kiểm tra ở Handler. Danh sách và form sửa phải thấy trạng thái thật của khóa chứ không phải bản đã duyệt. Tách khỏi `GET /courses` giữ Output Cache công khai nguyên vẹn.

## Đánh đổi / hệ quả
- Tìm theo Tiêu đề khóa học bằng `LIKE '%…%'` trên `f_unaccent(lower(title))`, không dùng index GIN: đủ cho số khóa của một Instructor hay của cả hệ thống ở quy mô MVP, đổi sang index khi chậm.
- Router của App quản trị đổi từ `BrowserRouter` sang router dữ liệu (`createBrowserRouter`) để form dùng `useBlocker` hỏi khi rời trang chưa lưu.
- Instructor chưa có Hồ sơ Instructor nhận danh sách rỗng, không rơi về "mọi khóa".
- Ô chọn Instructor của Admin đọc `GET /users?role=Instructor` từng trang 100 dòng; vẫn là danh sách chọn dài khi có rất nhiều Instructor.

## Bằng chứng
`backend/src/TeduMarket.Api/Course/CourseEndpoints.cs`, `backend/tests/TeduMarket.Api.IntegrationTests/Course/ManagedCourseTests.cs`.
