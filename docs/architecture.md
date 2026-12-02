# Kiến trúc — TEDU Market

Nguồn: [prd.md](prd.md), [domain-glossary.md](domain-glossary.md). Team size, deadline, ngân sách là N/A trong PRD, nên kiến trúc **giả định team nhỏ (vài dev), không có DevOps riêng, chạy 1 instance** (NFR-12, NFR-14). Các log mới ở đây có `status: Proposed`, chờ chủ dự án xác nhận.

## 1. Kiến trúc tổng quan

Hệ thống là **một backend .NET modular monolith** (Clean Architecture 4 project: Domain, Application, Infrastructure, Api; CQRS: ghi bằng EF Core + Aggregate, đọc bằng Dapper ra DTO — NFR-12) cộng hai frontend trong một monorepo: `StudentWeb` (Next.js 16, SSR/ISR cho SEO) và `AdminApp` (React SPA). Dữ liệu ở PostgreSQL 18; thumbnail ở MinIO; Video đã mã hóa ở thư mục ngoài wwwroot. Tất cả chạy trên 1 VPS (Docker Compose + Nginx). Module chia theo thư mục nghiệp vụ trong từng layer, gọi nhau qua Mediator/interface của Application; phía ghi không join bảng chéo module. Lý do chọn: [modular monolith](decision-logs/2026-11-11-chon-modular-monolith-clean-architecture-cqrs.md), [1 VPS](decision-logs/2026-11-11-chay-1-vps-docker-compose-nginx.md).

**Luồng mua:** Học viên Checkout → `Order` (New, hạn 15 phút) → `PaymentQr` → chuyển khoản → `PaymentHook` (X-API-Token) chuyển Order sang Paid bằng một UPDATE có điều kiện, **cùng transaction** ghi `OutboxMessage` và `RevenueShare` (PendingShare). Job nền đọc Outbox tạo `Enrollment` và gửi email qua Resend (NFR-02, NFR-05). StudentWeb hỏi trạng thái Order định kỳ (FR-11).

**Luồng nền** (BackgroundService trong process API, [không Hangfire](decision-logs/2026-11-11-job-nen-hosted-service-voi-outbox-thay-hangfire.md)): xử lý Outbox, quét Order Expired/Cancelled (FR-32, FR-52), worker ffmpeg tạo HLS cho Video (FR-35).

**Luồng video:** player xin token phát từ API (kiểm tra Enrollment / PreviewLesson / chủ khóa) → mọi request manifest, segment, key đi qua API kiểm tra token rồi Nginx phục vụ file ([log](decision-logs/2026-11-11-phat-video-hls-aes128-qua-api-va-nginx-xaccel.md)).

```mermaid
flowchart LR
  G[Khách / Học viên] -->|HTTPS| NX[Nginx www / admin / api]
  A[Admin / Instructor] -->|HTTPS| NX
  NX --> SW[StudentWeb Next.js<br/>session phía server]
  NX --> AA[AdminApp React SPA]
  NX -->|/api/v1, /connect| API[Api .NET<br/>OpenIddict + Modules + BackgroundService]
  SW -->|API client, token trong session| API
  AA -->|OIDC Code+PKCE| API
  BANK[Đối tác / chủ dự án gọi thử] -->|PaymentHook + X-API-Token| NX
  API -->|EF Core ghi, Dapper đọc| PG[(PostgreSQL 18)]
  API -->|presigned URL| MIO[(MinIO thumbnail)]
  AA -.->|PUT thumbnail| MIO
  API -->|ffmpeg HLS| VID[(Thư mục Video)]
  NX -.->|X-Accel-Redirect| VID
  API -->|email| RS[Resend]
  API -->|đăng nhập| GG[Google OIDC]
  API -->|log có cấu trúc| SEQ[Seq]
```

## 2. Tech Stack

| Thành phần | Lựa chọn | Lý do (gắn NFR) | Decision log |
|---|---|---|---|
| Kiểu kiến trúc | Modular monolith, Clean Architecture + CQRS (EF Core ghi / Dapper đọc) | NFR-12, NFR-14, NFR-16 | [log](decision-logs/2026-11-11-chon-modular-monolith-clean-architecture-cqrs.md) |
| Backend | .NET 10, ASP.NET Core Minimal API, OpenAPI, `/api/v1` | NFR-17, NFR-13 | — (ràng buộc input) |
| Mediator | Mediator (martinothamar, MIT) | NFR-17 | [log](decision-logs/2026-11-11-dung-mediator-martinothamar-thay-mediatr.md) |
| Validate request | FluentValidation chạy trong pipeline Mediator, lỗi 400 theo từng trường | FR-26 | [log](decision-logs/2026-11-12-dung-fluentvalidation-cho-validate-request.md) |
| CSDL | PostgreSQL 18 (full-text search + `unaccent`) | NFR-17, NFR-01, FR-44 | [PG18](decision-logs/2026-11-11-chon-postgresql-18.md), [FTS](decision-logs/2026-11-11-tim-kiem-fulltext-postgresql.md) |
| Authn | OpenIddict + ASP.NET Core Identity trong API; Google external login | NFR-06, NFR-14 | [log](decision-logs/2026-11-11-openiddict-chay-chung-trong-api-google-external.md), [SSO](decision-logs/2026-11-11-student-dang-nhap-google-sso.md) |
| StudentWeb | Next.js 16 App Router, SSR/ISR, session phía server (OIDC client tự viết trên Node crypto) | NFR-11, NFR-03, NFR-06 | [log](decision-logs/2026-11-11-chon-nextjs-16.md), [OIDC](decision-logs/2026-11-26-student-web-oidc-client-phia-server-o-t19.md) |
| AdminApp | React (Vite) SPA, `react-router`, `react-oidc-context` | NFR-06, NFR-17 | [log](decision-logs/2026-11-11-monorepo-pnpm-turborepo-api-client-openapi-ts.md), [router](decision-logs/2026-11-17-admin-app-react-router-font-va-vai-tro-gia.md) |
| API client | Monorepo pnpm + Turborepo, `@hey-api/openapi-ts` | NFR-13 | cùng log trên |
| Job nền | BackgroundService + bảng `OutboxMessage` | NFR-02, NFR-05 | [log](decision-logs/2026-11-11-job-nen-hosted-service-voi-outbox-thay-hangfire.md) |
| Chống Paid trùng | UPDATE có điều kiện + unique index | NFR-04 | [log](decision-logs/2026-11-11-chong-paid-hai-lan-bang-cap-nhat-co-dieu-kien.md) |
| Video | ffmpeg → HLS AES-128, thư mục riêng, API cấp token, Nginx X-Accel-Redirect | NFR-21, NFR-20 | [log](decision-logs/2026-11-11-phat-video-hls-aes128-qua-api-va-nginx-xaccel.md), [static](decision-logs/2026-11-11-video-static-folder-ma-hoa-ffmpeg.md), [phân quyền](decision-logs/2026-11-11-video-static-folder-phai-phan-quyen.md) |
| Bản duyệt gần nhất | `LastApprovedVersion` snapshot JSONB | NFR-01 | [log](decision-logs/2026-11-11-luu-ban-duyet-gan-nhat-bang-snapshot-jsonb.md) |
| Thumbnail | MinIO (S3), presigned URL | NFR-03, FR-23 | [log](decision-logs/2026-11-11-minio-luu-thumbnail-presigned-url.md) |
| Cache / rate limit | Output Cache + RateLimiter trong bộ nhớ, không Redis | NFR-01, NFR-10, NFR-12 | [log](decision-logs/2026-11-11-cache-trong-bo-nho-khong-dung-redis.md) |
| Email | Resend | NFR-18 | [log](decision-logs/2026-11-11-gui-email-bang-resend.md) |
| Bảo vệ hook | Header `X-API-Token` | NFR-07, NFR-22 | [log](decision-logs/2026-11-11-bao-ve-hook-bang-x-api-token.md) |
| Log | Serilog + Seq, CorrelationId (header `X-Correlation-Id`, có trong log, ProblemDetails và response); `/health/live`, `/health/ready` (PostgreSQL, MinIO) | NFR-15, NFR-14 | — |
| Test | xUnit, integration test với PostgreSQL thật (Testcontainers) | NFR-16, NFR-04 | — |
| Hosting | 1 VPS, Docker Compose, Nginx, CI chạy test trước deploy | NFR-14, NFR-19, NFR-16 | [log](decision-logs/2026-11-11-chay-1-vps-docker-compose-nginx.md) |

## 3. Module

Tên module theo cột Code của glossary; `Identity` và `Notification` là **tên kỹ thuật nội bộ**.

### Module: Course
- Trách nhiệm: `Course`, `Lesson`, `Category`, `PreviewLesson`, vòng đời `Draft` → `PendingApproval` → `Published`/`Rejected`, `CourseApproval`, `LastApprovedVersion`, danh sách + tìm kiếm + chi tiết công khai.
- FR: FR-01, 02, 17, 19–23, 36, 44, 45, 49, 51. Phụ thuộc: `Instructor`, `Video`, `Enrollment` (đọc, chặn xóa khóa).
- API (T25): `GET /api/v1/categories` (công khai, mảng `{categoryId, name}` xếp theo tên, Output Cache `Catalog`); `POST /api/v1/categories`, `PUT`/`DELETE /api/v1/categories/{categoryId}` (Admin; ghi xong xóa cache tag `catalog`). Tên bắt buộc ≤ 100 ký tự, duy nhất không phân biệt hoa thường (lỗi 400 gắn vào `name`); bảng `categories` có cột kỹ thuật `normalized_name` cho unique index. Xóa Category còn Khóa học bị chặn từ T26 (xem API T26; [log](decision-logs/2026-11-27-category-chi-co-ten-va-quy-tac-xoa-tam.md)).
- API (T26): `POST /api/v1/courses` (Instructor hoặc Admin; body `instructorProfileId`, `categoryId`, `title` ≤ 200, `description` ≤ 5000 tùy chọn, `price` số nguyên ≥ 0; Admin bắt buộc `instructorProfileId`, Instructor bỏ trống hoặc truyền hồ sơ của mình, người khác → 403) `PUT /api/v1/courses/{courseId}` (thay toàn bộ `categoryId`, `title`, `description`, `price`; Admin sửa mọi khóa, Instructor chỉ khóa của mình → 403) và `DELETE /api/v1/courses/{courseId}` (cùng quy tắc sở hữu, 204; khóa đã có Enrollment → 400 `COURSE_HAS_ENROLLMENT`, từ T41); `slug` sinh lúc tạo từ `title` (không dấu, chữ thường, nối `-`, trùng thì thêm `-2`, `-3`…, unique index `ux_courses_slug`, không đổi khi sửa tiêu đề) và có trong `CourseDto`; khóa luôn ở `Draft` trong T26, `Category` không tồn tại → 400 gắn vào `categoryId`. Bảng `courses` (FK `category_id` RESTRICT, không FK tới hồ sơ Instructor). Xóa Category còn khóa → 400 `CATEGORY_IN_USE`; xóa Hồ sơ Instructor còn khóa (mọi trạng thái) → 400 `INSTRUCTOR_HAS_COURSES` qua cổng `IInstructorCourseGate` ([log](decision-logs/2026-11-27-khoa-hoc-truong-chu-khoa-va-rang-buoc-xoa.md)).
- API (T27): `GET`/`POST /api/v1/courses/{courseId}/lessons` (Admin hoặc Instructor sở hữu khóa; `GET` trả mảng `{lessonId, courseId, lessonTitle, lessonOrder, isPreview}` theo thứ tự, `POST` body `lessonTitle` bắt buộc ≤ 200, thêm vào cuối khóa), `PUT`/`DELETE /api/v1/courses/{courseId}/lessons/{lessonId}` (sửa `lessonTitle`; xóa dồn lại `lessonOrder` liên tục từ 1), `PUT .../lessons/order` (body `lessonIds` đủ mọi bài của khóa theo thứ tự mới; thiếu/thừa/trùng → 400 gắn vào `lessonIds`) và `PUT .../lessons/{lessonId}/preview` (body `isPreview` bắt buộc; đánh dấu/bỏ `PreviewLesson`). Quyền sở hữu kiểm tra ở Handler như T26; bài không thuộc khóa trên đường dẫn → 404. Bảng `lessons` (FK `course_id` CASCADE nên xóa khóa xóa bài; index `ix_lessons_course_id_lesson_order` không unique để sắp xếp lại trong một lần lưu; video gắn ở T38). Cờ xem thử trên chi tiết khóa công khai thuộc T31 ([log](decision-logs/2026-11-27-bai-hoc-truong-thu-tu-va-api-xem-thu.md)).
- API (T28): `POST /api/v1/courses/{courseId}/thumbnail-upload` (Admin hoặc Instructor sở hữu khóa; body `contentType` ∈ `image/jpeg`, `image/png`, `image/webp` và `contentLength` 1…2 MB, sai → 400 gắn vào `contentType`/`contentLength`) trả `{uploadUrl, objectKey, contentType, contentLength, expiresAt}`: `uploadUrl` là presigned PUT (SigV4, hết hạn sau 5 phút) buộc đúng `Content-Type` và `Content-Length` đã khai nên MinIO từ chối file sai kiểu/dung lượng; client PUT file thẳng lên MinIO rồi gọi `PUT /api/v1/courses/{courseId}/thumbnail` (body `objectKey`) để gắn: khóa phải đúng dạng `{courseId}/{guid}.{jpg|png|webp}` của chính khóa này và ảnh phải đã có trong MinIO (HEAD), sai → 400 gắn vào `objectKey`; gắn lại thì thay khóa cũ (ảnh cũ bị xóa khỏi MinIO sau khi lưu, lỗi xóa chỉ ghi log). `CourseDto` có `thumbnailUrl` (`null` khi chưa có) = `{Minio:PublicEndpoint}/{bucket}/{objectKey}`. Cột `courses.thumbnail_key`. Ký URL tự cài, không thêm thư viện S3 ([log](decision-logs/2026-11-27-tu-cai-chu-ky-presigned-url-cho-thumbnail.md)).
- API (T29): vòng đời duyệt, mỗi chuyển đổi một `POST` trả `CourseDto` (có `status` và `rejectionReason`): `/api/v1/courses/{courseId}/submission` (Gửi duyệt: Admin hoặc Instructor sở hữu; `Draft` → `PendingApproval`, riêng Admin → `Published` vì Admin đăng không cần duyệt), `.../resubmission` (Gửi lại: `Rejected` → `PendingApproval`, cùng quyền), `.../approval` (Duyệt: chỉ Admin, `PendingApproval` → `Published`) và `.../rejection` (Từ chối: chỉ Admin, body `rejectionReason` bắt buộc ≤ 1000 ký tự, lỗi 400 gắn vào `rejectionReason`; `PendingApproval` → `Rejected`). Gửi duyệt/Gửi lại khóa chưa có Bài học → 400 `COURSE_HAS_NO_LESSON`; sai trạng thái nguồn → 400 `INVALID_COURSE_STATUS`. Cột `courses.rejection_reason` (xóa khi Gửi lại hoặc Duyệt), mỗi lần Từ chối còn ghi thêm một `CourseRejection` (bảng `course_rejections`, FK `course_id` CASCADE, không xóa khi Gửi lại; T103), xem bằng `GET /api/v1/courses/{courseId}/rejections` (Admin hoặc Instructor sở hữu; mảng `{courseRejectionId, courseId, rejectionReason, rejectedByUserId, rejectedAt}` mới nhất trước) ([log](decision-logs/2026-11-30-api-vong-doi-duyet-khoa-hoc-va-ly-do-tu-choi.md)). Danh sách công khai chỉ lấy khóa `Published` (T31).
- API (T30): không thêm endpoint. `LastApprovedVersion` là bảng `last_approved_versions` (`course_id` khóa chính và khóa ngoại CASCADE, `snapshot` jsonb gồm thông tin khóa và danh sách Bài học `{lessonId, lessonTitle, lessonOrder, isPreview}`, `approved_at`), mỗi khóa tối đa một dòng, thay nguyên snapshot chứ không sửa từng phần. `CourseVersioning` ghi snapshot trong cùng lần lưu khi Admin Duyệt, khi Admin Gửi duyệt (đăng thẳng) và khi Admin sửa khóa `Published` (thông tin, thumbnail, Bài học); Instructor sửa khóa `Published` thì khóa về `PendingApproval` và snapshot giữ nguyên. Khóa `Draft`, `PendingApproval`, `Rejected` sửa không đổi trạng thái. Thumbnail cũ còn trong snapshot thì không bị xóa khỏi MinIO. Endpoint đổi nội dung khóa, Gửi duyệt, Duyệt và xóa khóa xóa Output Cache tag `catalog`. Truy vấn công khai (T31) và quyền học/phát video (T56) đọc snapshot này ([log](decision-logs/2026-11-30-snapshot-ban-duyet-lam-moi-khi-admin-sua.md)).
- API (T31): `GET /api/v1/courses?categoryId=&sort=&pageNumber=&pageSize=` (công khai) trả `PagedResult` các khóa `Published`: `{courseId, title, slug, price, thumbnailUrl, categoryId, categoryName, instructorProfileId, instructorDisplayName}`; `sort` ∈ `newest` (mặc định, ngày tạo giảm dần), `priceAsc`, `priceDesc`, `pageSize` mặc định 12 tối đa 50, sai tham số → 400. `GET /api/v1/courses/{slug}` (công khai) trả chi tiết `{courseId, title, slug, description, price, thumbnailUrl, categoryId, categoryName, instructor{instructorProfileId, displayName, biography, avatarUrl}, lessons[{lessonId, lessonTitle, lessonOrder, isPreview}]}`; khóa không có hoặc không `Published` → 404. Nội dung khóa đọc từ snapshot `last_approved_versions` (khóa chờ duyệt lại, bị từ chối, chưa đăng không lọt vào), Hồ sơ Instructor đọc bản mới nhất; mỗi loại một câu SQL Dapper (`PublishedCourseDapperReader`), Output Cache `Catalog` 60 giây vary theo query, `PUT /api/v1/instructor-profiles/{id}` xóa cache tag `catalog`. Index: `ix_courses_published_created_at` (một phần, `status = 'Published'`) và index biểu thức `ix_last_approved_versions_category_id`, `_price`, `_slug` trên snapshot ([log](decision-logs/2026-11-30-truy-van-cong-khai-doc-snapshot-va-ho-so-moi-nhat.md)).
- API (T32): `GET /api/v1/courses` thêm tham số `q` (`SearchText`, tối đa 200 ký tự, quá dài → 400 gắn vào `searchText`; trống hoặc toàn khoảng trắng coi như không tìm), kết hợp được với `categoryId`, `sort`, phân trang (`totalCount` là số khóa khớp). Tìm full-text trong tiêu đề, mô tả và tiêu đề các Bài học của `LastApprovedVersion` (khóa chờ duyệt lại không lọt vào, Admin sửa khóa `Published` thì kết quả đổi theo snapshot mới). Migration `AddCourseSearchVector`: extension `unaccent`, hàm `f_unaccent` (bọc `unaccent` với từ điển cố định, khai báo `IMMUTABLE` để dùng trong cột sinh) và `course_search_text(snapshot)`, cột sinh `last_approved_versions.search_vector` (`to_tsvector('simple', f_unaccent(...))`, STORED) có index GIN `ix_last_approved_versions_search_vector`. Từ khóa luôn là tham số Dapper ([log](decision-logs/2026-11-30-tim-kiem-fulltext-unaccent-tren-snapshot.md)); cách dựng truy vấn đã đổi ở T80.
- API (T80): `q` được `PublishedCourseSearch.ToPrefixQuery` (Application) tách thành các từ chỉ gồm chữ và số (NFC), nối AND, mỗi từ khớp tiền tố (`lập trì` → `lập:* & trì:*`); cú pháp người dùng gõ (`"`, `-`, `OR`, `&`, `|`, `(`, `:`) bị bỏ, không thể thành cú pháp `tsquery`. Truy vấn: `search_vector @@ to_tsquery('simple', f_unaccent(@SearchQuery))`; `q` không có từ nào (`!!!`) trả danh sách rỗng. `sort` thêm `relevance` (`ts_rank` giảm dần, rồi ngày tạo): mặc định khi có `q` mà không truyền `sort`; không có `q` thì như `newest` ([log](decision-logs/2026-11-30-tim-kiem-tien-to-va-xep-hang-lien-quan.md)).
- Web (T36): `/courses` (và `/`, cùng màn hình) là Server Component trong `apps/student-web`: đọc query string `search` (→ `q` của API, tối đa 200 ký tự), `category` (guid), `sort` ∈ `newest`/`priceAsc`/`priceDesc`/`relevance` (`relevance` chỉ khi có `search`), `page` (từ 1); gọi `GET /api/v1/courses` (`pageSize` 12) và `GET /api/v1/categories` qua `packages/api-client` với `API_URL`; bộ lọc là form `GET`, phân trang bằng liên kết; `loading.tsx` (Skeleton) và `error.tsx` ("Thử lại") ([log](decision-logs/2026-12-01-danh-sach-khoa-hoc-form-get-va-tham-so-search.md)).
- Web (T37): `/courses/[slug]` là Server Component trong `apps/student-web`: gọi `GET /api/v1/courses/{slug}` qua `packages/api-client` (`fetchCourseDetail`, bọc `cache` để `generateMetadata` và trang dùng chung một lần gọi); `<title>`, `description` (Mô tả khóa học gộp khoảng trắng, cắt 160 ký tự), canonical và Open Graph riêng mỗi khóa; hiện Giá, Bài học theo thứ tự (nhãn Xem thử), Hồ sơ Instructor; API 404 → `notFound()` (trang không tìm thấy kèm nút về Danh sách khóa học), lỗi khác → `error.tsx` ("Thử lại"); `loading.tsx` (Skeleton). Nút Thêm vào giỏ/Vào học và phát Bài học xem thử chưa có (T44, FR-45/46) ([log](decision-logs/2026-12-01-chi-tiet-khoa-hoc-tra-200-khi-khong-tim-thay.md)).
- API (T33): `GET /api/v1/managed-courses?pageNumber=&pageSize=&status=&q=&sort=` (Admin hoặc Instructor; Admin thấy mọi khóa, Instructor chỉ khóa của Hồ sơ Instructor mình, chưa có hồ sơ thì rỗng; mọi trạng thái; `status` ∈ `Draft`, `PendingApproval`, `Published`, `Rejected`; `q` lọc theo Tiêu đề khóa học chứa chuỗi (không phân biệt hoa thường, gõ không dấu vẫn khớp, ký tự `%` `_` `\` được coi là chữ thường, tối đa 200 ký tự); `sort` ∈ `newest` (mặc định, mới tạo trước), `titleAsc`/`titleDesc`, `priceAsc`/`priceDesc`, `statusAsc`/`statusDesc`, `updatedAsc`/`updatedDesc`; `pageSize` mặc định 20 tối đa 50; sai tham số → 400) trả `PagedResult` các `{courseId, title, slug, price, status, thumbnailUrl, categoryId, categoryName, instructorProfileId, instructorDisplayName, updatedAt}`, đọc bảng `courses` bằng Dapper (`ManagedCourseDapperReader`), không cache. `GET /api/v1/courses/{courseId}` (Admin hoặc Instructor sở hữu, 404 khi không có, 403 khi không phải chủ) trả `CourseDto` để nạp form sửa. Hai endpoint này không đọc snapshot nên thấy cả khóa chờ duyệt, bị từ chối ([log](decision-logs/2026-11-30-api-doc-khoa-hoc-cho-app-quan-tri.md)).
- Thuật ngữ: `RejectionReason`, `Resubmit`. Truy vấn công khai đọc `LastApprovedVersion` (chỉ khi `Published`); khóa sửa khi `Published` → `PendingApproval` (Admin sửa thì không cần duyệt).

### Module: Instructor
- Trách nhiệm: `InstructorApproval` (gán role + tạo `InstructorProfile`), sửa hồ sơ của mình, `InstructorShareRate` đặt/xóa.
- API (T21): `POST /api/v1/users/{userId}/instructor-approval` (Admin; chỉ người có role `Student` và chưa là Instructor; gán role và tạo `InstructorProfile` trong một lần lưu, [log](decision-logs/2026-11-26-duyet-instructor-gan-role-cung-transaction-voi-ho-so.md)); `GET /api/v1/users?role=&pageNumber=&pageSize=` (Admin; danh sách người dùng kèm vai trò, Id Hồ sơ Instructor và Tên hiển thị, đọc bằng Dapper). Duyệt xong thì mọi token cũ của người đó bị thu hồi (`IUserSessionRevoker`), phải đăng nhập lại để có role Instructor.
- API (T22): `GET /api/v1/instructor-profiles/me` (Instructor), `GET`/`PUT /api/v1/instructor-profiles/{instructorProfileId}` (chủ hồ sơ hoặc Admin; Instructor đụng hồ sơ người khác → 403), `DELETE` cùng đường dẫn (Admin; xóa hồ sơ và gỡ role `Instructor` trong một lần lưu, rồi thu hồi mọi token của người đó). Nội dung hồ sơ: tên hiển thị (bắt buộc ≤ 100 khi cập nhật), giới thiệu (≤ 2000), ảnh đại diện Url http/https; `PUT` thay toàn bộ. Đọc bằng Dapper ([log](decision-logs/2026-11-26-noi-dung-ho-so-instructor-va-nghia-cua-xoa.md)). Hiển thị trên khóa học thuộc module Course. Xóa hồ sơ còn khóa học bị chặn từ T26. Các endpoint này khai báo `.Produces<T>()` nên `openapi.json` và `api-client` có kiểu phản hồi (T98).
- FR: FR-18, 39, 40, 43. Phụ thuộc: `Identity`, `Revenue` (đọc `DefaultShareRate`).

### Module: Video
- Trách nhiệm: nhận upload mp4 ≤ 1 GB, worker ffmpeg → HLS AES-128, `VideoProcessingStatus`, cấp token phát và phục vụ file qua endpoint kiểm tra quyền, `VideoErrorReport`.
- FR: FR-16, 34, 35, 46, 50; NFR-20, 21. Phụ thuộc: `Enrollment` (kiểm tra quyền), `Course`.
- API (T38): `PUT /api/v1/courses/{courseId}/lessons/{lessonId}/video?fileName=` (Admin hoặc Instructor sở hữu khóa; thân request là chính file mp4, không multipart) trả `{videoId, lessonId, videoProcessingStatus, sizeBytes}` và `GET` cùng đường dẫn trả lại trạng thái (404 khi Bài học chưa có Video). Từ chối 400: `fileName` không đuôi `.mp4` hoặc `Content-Length` > 1 GB (lỗi gắn vào `fileName`/`contentLength`), 8 byte đầu không có hộp `ftyp` → `INVALID_VIDEO_FILE`, thân thực tế > 1 GB (kể cả gửi chunked) → `VIDEO_TOO_LARGE` và file ghi dở bị xóa; bài không thuộc khóa → 404. File gốc lưu ở `{VideoStorage:RootPath}/sources/{guid}.mp4` (tên sinh bằng GUID, mặc định `video-data`, ngoài wwwroot), Handler ghi luồng xuống đĩa chứ không đệm. Bảng `videos` (`lesson_id` unique, FK CASCADE, `source_file_name`, `size_bytes`, `video_processing_status` ∈ `Processing`, `Ready`, `Failed`); tải lại thì thay Video cũ (giữ `videoId`, về `Processing`, xóa file cũ). Tải lại thì cũng xóa thư mục HLS cũ ([log](decision-logs/2026-12-01-upload-video-thao-request-tho-va-thay-video.md)). `GET /api/v1/courses/{courseId}/lessons` (module Course, T40) trả thêm `videoProcessingStatus` (`Processing`/`Ready`/`Failed`, `null` nếu Bài học chưa có Video) bằng LEFT JOIN `videos` ở phía đọc (`LessonListItemDto`); các thao tác ghi Bài học vẫn trả `LessonDto` không có trường này.
- Worker ffmpeg (T39): `VideoEncodingBackgroundService` thăm dò mỗi `VideoEncoding:PollingInterval` (5 giây), `VideoEncodingProcessor` lấy mọi Video `Processing` và chạy tối đa `VideoEncoding:MaxParallelEncodings` (mặc định 2) tiến trình `ffmpeg` song song (NFR-12), gọi qua `IFfmpegRunner` bằng `ProcessStartInfo.ArgumentList` (không shell), timeout `VideoEncoding:Timeout` (30 phút, quá hạn thì giết cả cây tiến trình). Đầu ra ở `{VideoStorage:RootPath}/hls/{guid của file gốc}/`: `playlist.m3u8`, `segment%05d.ts` (4 giây, tham số `VideoEncoding:SegmentSeconds`), `key.bin` (16 byte ngẫu nhiên mỗi Video; playlist ghi URI khóa là `key.bin`, T56 thay bằng URL API phát). Xong thì `UPDATE` có điều kiện (đúng `VideoId`, đúng file gốc, vẫn `Processing`) sang `Ready`; ffmpeg lỗi/quá hạn/thiếu file thì `Failed` và dọn thư mục HLS; nếu Video đã bị tải lại trong lúc mã hóa thì bỏ kết quả cũ. Video `Processing` còn lại sau khi process chết được mã hóa lại ở lượt đầu sau khởi động; chỉ hỗ trợ 1 instance ([log](decision-logs/2026-12-01-worker-ffmpeg-tham-do-bang-videos-hls-aes128.md)).

### Module: Cart
- Trách nhiệm: `Cart` mỗi `Student` 1 giỏ; thêm/xóa khóa; chặn khóa đã có `Enrollment`.
- FR: FR-06, 29, 30. Phụ thuộc: `Coupon`, `Enrollment` (đọc), `Course` (đọc giá).
- API (T43, policy `Student` + Handler kiểm lại role; chỉ thao tác trên giỏ của người gọi, không có tham số định danh Học viên): `GET /api/v1/cart`; `POST /api/v1/cart/items` `{courseId}`; `DELETE /api/v1/cart/items/{courseId}`; `PUT /api/v1/cart/coupon` `{code}`; `DELETE /api/v1/cart/coupon`. Cả 5 trả `CartDto` `{items[{courseId, title, slug, price, thumbnailUrl, instructorDisplayName}], couponCode, listTotal, discountAmount, finalPrice, couponIssue}`, khóa mới thêm trước; nội dung và `Price` đọc từ `LastApprovedVersion` như Danh sách khóa học. Thêm khóa đã có `Enrollment` → 400 `COURSE_ALREADY_OWNED` ("Bạn đã sở hữu khóa này"); khóa không tồn tại hoặc không `Published` → 404; thêm trùng hoặc xóa khóa không có trong giỏ → 200, giỏ giữ nguyên. Áp Coupon lỗi → 400 `COUPON_NOT_FOUND` / `COUPON_EXPIRED` / `COUPON_NOT_APPLICABLE` và giỏ giữ nguyên (`code` trống hoặc quá 32 ký tự → 400 lỗi theo trường `code`). Xóa khóa cuối cùng thì bỏ luôn Coupon.
- Dữ liệu (T43): `carts` (`student_id` unique `ux_carts_student_id`, FK CASCADE tới `users`; `coupon_code` chỉ lưu mã, không FK tới `coupons`) và `cart_items` (PK `cart_id`+`course_id`; FK CASCADE tới `carts` và `courses`). Giá cuối **tính lại mỗi lần đọc** bằng `Coupon.CalculatePricing` (tìm Coupon qua `ICouponRepository.FindByCodeAsync`); Coupon đã xóa, hết hạn hoặc không còn áp dụng cho khóa trong giỏ thì giảm 0 và `couponIssue` nêu `errorCode` ([log](decision-logs/2026-12-01-gio-hang-luu-ma-coupon-va-tinh-gia-moi-lan-doc.md)). Checkout (T45) phải tính lại Giá cuối lúc tạo `Order`, không tin giá đã hiển thị.

### Module: Coupon
- Trách nhiệm: Admin tạo/quản lý `Coupon`; tính giá cuối theo %, thời hạn, giới hạn khóa.
- FR: FR-07, 31. Phụ thuộc: `Course` (đọc).
- API (T42): `GET /api/v1/coupons` (mọi `Coupon` kèm Tiêu đề khóa áp dụng, mới tạo trước), `POST`, `PUT`/`DELETE /api/v1/coupons/{couponId}`; chỉ Admin (policy `Admin` + Handler kiểm lại role). Lỗi 400 theo trường `code` (trùng, không phân biệt hoa thường), `discountPercent`, `expiresAt` (tạo mới phải ở tương lai), `courseIds` (rỗng khi giới hạn khóa hoặc có Id không tồn tại). Bảng `coupons` (`code` unique `ux_coupons_code`, `discount_percent` 1-100, `expires_at`, `applies_to_all_courses`) và `coupon_courses` (FK CASCADE tới `coupons` và `courses`). Tính giá: `Coupon.CalculatePricing` (Domain) trả Giá, Số tiền giảm, Giá cuối hoặc `COUPON_EXPIRED` / `COUPON_NOT_APPLICABLE` ([log](decision-logs/2026-12-01-coupon-pham-vi-han-dung-va-tinh-gia.md)); Giỏ hàng áp Coupon qua `PUT /api/v1/cart/coupon` (T43, xem module Cart).
- AdminApp (T42): `/coupons` (bảng Mã Coupon, Phần trăm giảm, Hạn dùng, Khóa học áp dụng; form tạo/sửa ngay trên bảng; chọn Khóa học áp dụng từ các khóa Đã đăng qua `GET /api/v1/managed-courses`).

### Module: Order
- Trách nhiệm: `Checkout` (idempotency key) → `Order` (+ dòng đơn, **tên kỹ thuật nội bộ**: `OrderItem`, giữ giá cuối và tỷ lệ chia sao chép khi `Paid`), máy trạng thái `New`/`OnHold`/`Paid`/`Expired`/`Cancelled`, `OrderResolution`, job hết hạn/tự hủy, lịch sử đơn.
- FR: FR-08, 09, 24, 32, 33, 37, 52. Phụ thuộc: `Cart`, `Coupon`, `Enrollment`, `Revenue`. Checkout từ chối khóa đã `Enrollment` hoặc đang nằm trong đơn `New`/`OnHold` còn hiệu lực.
- API (T45, policy `Student` + Handler kiểm lại role; nhóm rate limit `Checkout` 10 request/phút/người dùng, vượt → 429 `RATE_LIMITED`): `POST /api/v1/orders` (Checkout), header bắt buộc `Idempotency-Key` (tối đa 100 ký tự; thiếu → 400 lỗi theo trường `idempotencyKey`), không có body. Trả 200 `OrderDto` `{orderId, orderCode, status, items[{courseId, price, finalPrice}], couponCode, listTotal, discountAmount, finalPrice, createdAt, expiresAt}`; `status` luôn `New` khi vừa tạo, `expiresAt` = `createdAt` + 15 phút. Cùng `Idempotency-Key` của cùng Học viên → trả lại đúng Đơn đã tạo (kể cả khi giỏ đã trống), không tạo Đơn mới; hai request song song cùng khóa → 1 request tạo Đơn, request thua trả 409 `CONFLICT` và gọi lại sẽ nhận Đơn đó. Lỗi 400: `CART_EMPTY`, `COURSE_ALREADY_OWNED` (khóa đã có `Enrollment`), `COURSE_IN_ACTIVE_ORDER` (khóa nằm trong Đơn `New` còn hạn hoặc `OnHold` của chính Học viên), `COURSE_NOT_AVAILABLE` (khóa trong giỏ không còn `Published`), `COUPON_NOT_FOUND` / `COUPON_EXPIRED` / `COUPON_NOT_APPLICABLE` (Coupon trong giỏ không còn áp được: không tự bán giá đầy đủ, giỏ giữ nguyên). Hai Checkout song song khác khóa cùng giỏ chỉ tạo 1 Đơn (xóa dòng giỏ đồng thời gây xung đột → 409). `IOrderReader.HasAnyForCourseAsync` (Application, Dapper) cho Course hỏi khóa đã có Đơn: `DELETE /api/v1/courses/{courseId}` khóa đã nằm trong Đơn → 400 `COURSE_HAS_ORDER`. Checkout lỗi thì giỏ giữ nguyên; thành công thì giỏ bị làm trống (khóa và Coupon) trong cùng transaction tạo Đơn.
- Job quét Đơn quá hạn (T48): `OrderExpirationBackgroundService` (Infrastructure) quét mỗi `OrderExpiration:PollingInterval` (30 giây; `OrderExpiration:Enabled` = false để tắt) và gọi `OrderExpirationProcessor`, chạy 2 câu `UPDATE` có điều kiện trạng thái theo index `ix_orders_status_expires_at` `(status, expires_at)`: `Expired` quá `Order.ExpiredGracePeriod` (1 giờ) kể từ `expires_at` → `Cancelled` (FR-52), rồi `New` có `expires_at <= now` → `Expired` (FR-32). Mốc hủy tính từ `expires_at` (chưa có cột thời điểm Hết hạn); `Paid`/`OnHold`/`Cancelled` không bị đổi, Hook đổi Đơn đồng thời không bị ghi đè, nhiều instance quét song song vẫn đúng. Việc thu hồi `Enrollment` khi `Cancelled` thuộc T51.
- Dữ liệu (T45): `orders` (`order_code` unique `ux_orders_order_code`, 10 ký tự A-Z/2-9 bỏ ký tự dễ nhầm; `student_id` FK RESTRICT tới `users`; `status` chuỗi `New`/`OnHold`/`Paid`/`Cancelled`/`Expired`; `coupon_code` chỉ lưu mã; `list_total`, `discount_amount`, `final_price` `numeric(18,0)`; `idempotency_key`, unique cùng `student_id` `ux_orders_student_id_idempotency_key`; `created_at`, `expires_at`) và `order_items` (PK `order_id`+`course_id`; `price`, `final_price` `numeric(18,0)`; FK CASCADE tới `orders`, RESTRICT tới `courses`). Giá cuối từng khóa tính bằng `Coupon.CalculateLinePrices` (cùng cách làm tròn xuống đồng với `CalculatePricing`, tổng dòng = Giá cuối giỏ). Tỷ lệ chia (`RevenueShare`) chưa lưu ở T45, sao chép lúc `Paid` (T47). Handler Checkout ghi giỏ qua `ICartRepository`/`Cart.Clear` thay vì chạm bảng giỏ ([log](decision-logs/2026-12-02-checkout-idempotency-khoa-trung-va-xoa-gio.md)).

### Module: Payment
- Trách nhiệm: `PaymentQr` (VietQR, tài khoản nhận từ `appsettings.json`), `TransferContent` duy nhất, `PaymentHook`, `Payment` (ghi mỗi lần hook báo tiền), `AmountDiscrepancy`.
- FR: FR-10–13, 53; NFR-04, 07, 10. Phụ thuộc: `Order`.
- Hook nhận `transferContent`, `amount` (+ `transactionReference` nếu có). Đủ tiền, đơn `New` còn hạn hoặc `OnHold` → `Paid`, 200; đã `Paid` → 200 không đổi gì; `Expired`/`Cancelled` hoặc `New` quá `ExpiresAt` → `OnHold`, 200 (FR-53); thừa/thiếu → `OnHold`, 400.
- API (T46, policy `Student` + Handler kiểm lại role, chỉ Đơn của chính người gọi; Đơn của người khác hoặc không có → 404): `GET /api/v1/orders/{orderId}` trả `OrderDto` (FR-11, màn hình Thanh toán hỏi định kỳ nên không chịu rate limit); `GET /api/v1/orders/{orderId}/payment` (nhóm rate limit `Checkout`) trả `OrderPaymentDto` `{orderId, orderCode, amount, transferContent, qrPayload, bankBin, accountNumber, accountName, expiresAt}`; Đơn không ở trạng thái `New` hoặc đã quá `expiresAt` → 400 `ORDER_NOT_PAYABLE`. `transferContent` = `OrderCode` (duy nhất nhờ `ux_orders_order_code`, `TransferContent.From` ở Domain); `qrPayload` do `VietQrPayload.Build` (Domain) dựng theo EMVCo/VietQR (tag 38 NAPAS `QRIBFTTA`, 54 số tiền, 62/08 nội dung, 63 CRC16-CCITT) để web vẽ Mã QR. Tài khoản nhận tiền: mục `Payment` (`BankBin`, `AccountNumber`, `AccountName`) trong `appsettings.json` qua `IPaymentAccountProvider`; thiếu cấu hình → 500 `INTERNAL_ERROR`. Không có bảng mới ([log](decision-logs/2026-12-02-ma-qr-vietqr-dung-tai-cho-noi-dung-chuyen-khoan-la-ma-don.md)).
- `errorCode`: `INVALID_TOKEN`, `ORDER_NOT_FOUND`, `AMOUNT_MISMATCH`, `INVALID_REQUEST` (400); `INTERNAL_ERROR` (500).
- Hook (T47): `POST /api/v1/payments/hook`, không cần đăng nhập, header `X-API-Token` so với `PaymentHook:ApiToken` (biến `PaymentHook__ApiToken`, không commit; so sánh thời gian cố định bằng SHA-256 + `FixedTimeEquals`; chưa cấu hình token thì từ chối mọi request). Body `{transferContent, amount, transactionReference?}` (`transferContent` khớp `OrderCode` không phân biệt hoa thường, `amount` đồng nguyên dương). 200 `{orderStatus}`; lỗi `{errorCode, errorMessage}` (400 `INVALID_TOKEN` / `INVALID_REQUEST` / `ORDER_NOT_FOUND` / `AMOUNT_MISMATCH`, 500 `INTERNAL_ERROR`, do `GlobalExceptionHandler` bắt riêng đường dẫn Hook); rate limit theo IP 60 request/phút (policy `PaymentHook`, vượt → 429 `RATE_LIMITED`). `ReceivePaymentHookCommandHandler` gọi `IOrderPaidRecorder` (Infrastructure): trong 1 transaction, `UPDATE orders SET status = 'Paid' WHERE order_id = … AND (status = 'OnHold' OR (status = 'New' AND expires_at > now))`, nếu đổi đúng 1 dòng thì ghi tiếp `Payment` và `OutboxMessage` loại `order.paid` (payload `{orderId, studentId, courseIds}`, T50 tạo `Enrollment` từ đây) rồi commit; không dòng nào đổi thì không ghi gì, Đơn đã `Paid` thì trả 200 (gọi trùng/đồng thời chỉ 1 lần `Paid`, 1 `Payment`, 1 `OutboxMessage`). Sai số tiền hoặc Đơn không còn nhận thanh toán (T49, FR-13, FR-53): handler gọi `IOrderOnHoldRecorder` (Infrastructure): trong 1 transaction, `UPDATE orders SET status = 'OnHold' WHERE order_id = … AND status <> 'Paid'`, nếu đổi 1 dòng thì ghi `Payment` (mỗi lần Hook báo 1 dòng) và, khi số tiền khác `FinalPrice`, `AmountDiscrepancy`; Đơn đã `Paid` (hook khác thắng) thì không ghi gì, trả 200 `Paid`. Sai số tiền → luôn 400 `AMOUNT_MISMATCH` sau khi đã ghi `Payment` + `AmountDiscrepancy` và đưa Đơn sang `OnHold`, kể cả Đơn `Expired`/`Cancelled`/`New` quá hạn; đúng số tiền mà Đơn `Expired`/`Cancelled`/`New` quá hạn → 200 `{orderStatus: "OnHold"}`. Không tạo `OutboxMessage` `order.paid` nên không có `Enrollment`. Khi `IOrderPaidRecorder` thua race với job hết hạn (Đơn vừa `Expired`), handler rơi sang đường `OnHold` này ([log](decision-logs/2026-12-02-hook-sai-tien-don-het-han-ghi-dang-cho.md)). `RevenueShare` ghi cùng transaction ở T60.
- Dữ liệu (T47): `payments` (`payment_id`, `order_id` FK RESTRICT tới `orders` + `ix_payments_order_id`, `amount` `numeric(18,0)`, `transfer_content`, `transaction_reference` tùy chọn tối đa 100 ký tự, `received_at`); mỗi lần Hook làm Đơn `Paid` ghi 1 dòng ([log](decision-logs/2026-12-02-hook-thanh-toan-ghi-paid-payment-outbox-trong-recorder.md)).
- Dữ liệu (T49): `amount_discrepancies` (`amount_discrepancy_id`, `order_id` FK RESTRICT + `ix_amount_discrepancies_order_id`, `payment_id` FK RESTRICT + unique `ux_amount_discrepancies_payment_id`, `expected_amount` = Giá cuối lúc báo, `received_amount`, `amount` = nhận − kỳ vọng: dương là thừa, âm là thiếu, `recorded_at`, đều `numeric(18,0)`); chỉ ghi. Admin xem Chênh lệch tiền qua danh sách Đơn: T52.

### Module: Enrollment
- Trách nhiệm: tạo `Enrollment` từ Outbox (idempotent, unique Student+Course), thu hồi khi `Cancelled`, `MyCourses`, email hoàn thành đơn.
- FR: FR-14, 15, 33 (thu hồi), 16 (quyết định quyền học). Phụ thuộc: `Order`, `Notification`.
- API (T41): bảng `enrollments` (`student_id`, `course_id`, `enrolled_at`; unique `ux_enrollments_student_id_course_id`; FK RESTRICT tới `users` và `courses`); `Enrollment` chưa có đường tạo trong API (T50 tạo từ Outbox). `IEnrollmentReader` (Application, Dapper): `ExistsAsync(studentId, courseId)` (Cart/Order/Video hỏi quyền sở hữu), `HasAnyForCourseAsync(courseId)`, `ListMyCoursesAsync(studentId)`. `GET /api/v1/my-courses` (policy `Student`, chỉ trả khóa của người gọi, mới ghi danh trước) trả mảng `{courseId, title, slug, thumbnailUrl, instructorDisplayName, enrolledAt}` đọc từ `LastApprovedVersion` nên khóa chờ duyệt lại/bị từ chối vẫn hiện bản đã mua. `DELETE /api/v1/courses/{courseId}` khóa đã có Enrollment → 400 `COURSE_HAS_ENROLLMENT` ([log](decision-logs/2026-12-01-enrollment-khoa-ngoai-restrict-va-chan-xoa-khoa.md)).

### Module: Revenue
- Trách nhiệm: `RevenueShare` (`PendingShare` → duyệt), `Balance`, `Payout` không vượt `Balance`, dashboard `Revenue`, `DefaultShareRate` từ cấu hình.
- FR: FR-25, 38, 39, 47, 48. Phụ thuộc: `Instructor` (đọc `InstructorShareRate`), `Order`.

### Module: Identity
- Trách nhiệm: OpenIddict + ASP.NET Core Identity (endpoint `/connect/authorize`, `/connect/token`; bắt buộc PKCE), vai trò `Student`/`Instructor`/`Admin` (`Guest` = chưa đăng nhập; Instructor giữ thêm vai trò Student, [log](decision-logs/2026-11-25-cau-hinh-identity-openiddict-cho-t13.md)), policy theo role, `ICurrentUser` + `OwnershipGuard` cho kiểm tra sở hữu, Google login, seeding `Admin`, trang đăng nhập email + mật khẩu của Admin (`/account/login`, HTML do API dựng), đăng nhập Google của Học viên/Instructor (`/connect/authorize?identity_provider=google` → `/account/google` → Google → `/account/google/callback`; lần đầu tạo Học viên và id_token của lần đổi code đó có claim `first_sign_in=true` (FR-27, toast chào mừng), lỗi trả `error=access_denied` về `redirect_uri` của client, [log](decision-logs/2026-11-26-dang-nhap-google-hoc-vien-o-t16.md)), đổi mật khẩu (`POST /api/v1/account/change-password`, chỉ Admin), đăng xuất `/connect/logout` thu hồi mọi token của người dùng, đăng ký client OIDC `admin-app`/`student-web` từ cấu hình ([log](decision-logs/2026-11-25-dang-nhap-admin-dang-xuat-thu-hoi-token.md)).
- FR: FR-03, 04, 05, 41, 42. Phụ thuộc: `Notification` (email chào mừng FR-27).

### Module: Notification
- Hạ tầng Outbox dùng chung (T17, không thuộc module nghiệp vụ nào): `OutboxMessage` (Domain), `IOutboxMessageRepository` ghi cùng unit of work với thay đổi nghiệp vụ, `IOutboxMessageHandler` (Application; mỗi loại message một handler, idempotent), `OutboxProcessor` + `OutboxBackgroundService` (Infrastructure; cấu hình mục `Outbox`: `Enabled`, `PollingInterval`, `BatchSize`).
- Trách nhiệm: gửi email qua Resend từ `OutboxMessage`, retry; tách khỏi Enrollment để lỗi email không chặn quyền học. `IEmailSender` (Application) do `ResendEmailSender` (Infrastructure, REST `POST /emails`, header `Idempotency-Key` = `OutboxMessageId`) hiện thực; `SendWelcomeEmailOutboxHandler` xử lý message `notification.welcome-email` do `GoogleAccountService` ghi cùng transaction tạo Học viên. Cấu hình: `Resend:ApiKey`, `Resend:FromAddress`, `Notification:StudentWebUrl` ([log](decision-logs/2026-11-26-gui-email-resend-qua-http-o-t18.md)).
- FR: FR-14 (email), FR-27; NFR-18. Phụ thuộc: không.

## 4. Bảo mật

**Authn:** Code + PKCE (NFR-06). AdminApp (`react-oidc-context`, client public `admin-app`, `/sign-in` → API `/connect/authorize` (thêm `identity_provider=google` cho Instructor) → `/auth/callback`) giữ token trong bộ nhớ SPA (`InMemoryWebStorage`), vai trò lấy từ claim `role` của id_token chỉ để chọn sidebar/menu, đăng xuất gọi `/connect/logout`, Đổi mật khẩu gọi `POST /api/v1/account/change-password` rồi đăng xuất ([log](decision-logs/2026-11-26-man-hinh-sign-in-cua-app-quan-tri-o-t20.md)); StudentWeb là OIDC client phía server (client confidential `student-web`; `/sign-in` → API `/connect/authorize?identity_provider=google` → trang `/sign-in/callback` ("Đang đăng nhập…") → `/sign-in/complete` đổi code; `/sign-out`), token trong cookie session httpOnly mã hóa AES-256-GCM (`tm_session.*`), không dùng localStorage; `proxy.ts` gia hạn phiên bằng refresh token khi access token hết hạn và chuyển Khách vào Giỏ hàng, Khóa học của tôi, Lịch sử đơn, Thanh toán sang đăng nhập rồi quay lại ([log](decision-logs/2026-11-26-student-web-oidc-client-phia-server-o-t19.md)). Đăng xuất (`/connect/logout`) thu hồi token (FR-04); API kiểm tra token còn hiệu lực trong DB nên token bị thu hồi bị từ chối ngay. `PaymentHook` chỉ dùng `X-API-Token` (không qua OIDC), so sánh thời gian cố định, sai/thiếu → 400 `INVALID_TOKEN`, không đổi dữ liệu (NFR-07).

**Authz (FR-05, NFR-08):** policy theo role ở endpoint + kiểm tra sở hữu trong Handler (chống IDOR). Ma trận:

| Hành động | Guest | Student | Instructor | Admin |
|---|---|---|---|---|
| Xem danh sách/chi tiết, `PreviewLesson` | ✔ | ✔ | ✔ | ✔ |
| Cart, Checkout, `MyCourses`, lịch sử đơn | — | của mình | của mình (cũng là Student) | — |
| Xem Video (không xem thử) | — | có `Enrollment` | khóa của mình | ✔ |
| Gửi `VideoErrorReport` | — | có `Enrollment` | — | xem/nhận |
| Tạo/sửa Course, Lesson, upload Video, đánh dấu `PreviewLesson` | — | — | khóa của mình | mọi khóa |
| Gửi duyệt, `Resubmit`, sửa `InstructorProfile` | — | — | của mình | — |
| `CourseApproval`, Category, Coupon, Instructor, `OrderResolution`, danh sách Order, tỷ lệ chia, duyệt `PendingShare`, `Payout` | — | — | — | ✔ |
| Dashboard `Revenue`, `Balance` | — | — | của mình | tất cả |

**Secret (NFR-22):** mật khẩu Admin seed sinh ngẫu nhiên, ghi `secret.json` (trong `.gitignore`), lưu băm bằng Identity (PBKDF2). Seeding chạy một lần lúc `api` khởi động (`AdminSeedHostedService`), file mặc định `secrets/secret.json` dưới thư mục gốc ứng dụng ([log](decision-logs/2026-11-25-seeding-admin-chay-luc-api-khoi-dong.md)). `X-API-Token`, Google client secret, Resend key, khóa MinIO, khóa ký token phát video đọc từ biến môi trường/file bí mật ngoài source control. Tài khoản nhận QR không phải secret nên để `appsettings.json` ([log](decision-logs/2026-11-11-qr-vietqr-tai-khoan-trong-appsettings.md)).

**Threat mặc định:**
- Injection: Dapper chỉ dùng tham số; không nối chuỗi SQL. Tìm kiếm dùng `websearch_to_tsquery` với tham số.
- IDOR/mass assignment: Handler kiểm tra sở hữu (Order, Cart, Course, Lesson); DTO nhận vào khai báo tường minh.
- Upload (FR-35): kiểm tra đuôi, magic bytes mp4 và 1 GB ở Nginx + Kestrel; tên file sinh bằng GUID; ffmpeg gọi bằng danh sách tham số (không qua shell), có timeout. Thumbnail: presigned PUT giới hạn kiểu/dung lượng.
- XSS: React escape mặc định; mô tả khóa nếu cho HTML phải sanitize phía server. CSRF: API dùng Bearer; cookie session StudentWeb `SameSite=Lax`.
- Rate limit (NFR-10): nhóm checkout/payment 10 request/phút/người dùng → 429; hook thêm giới hạn theo IP để chống dò token.
- NFR-09: HTTPS ở Nginx, CORS chỉ origin AdminApp và StudentWeb (cấu hình `Cors:AllowedOrigins`, danh sách ngăn bởi dấu phẩy), security headers (`SecurityHeadersMiddleware`). Output Cache policy `Catalog` 60 s, tag `catalog` để xóa cache; rate limit policy `Checkout` dùng `ApiPolicies` (`Api/Common`), vượt giới hạn trả 429 `errorCode: RATE_LIMITED`. Lỗi trả ProblemDetails, không lộ stack trace (FR-26).
- Log không ghi token, mật khẩu; `Payout`, `OrderResolution` lưu người thực hiện.

## 5. Performance

| Mục tiêu | Cách đạt |
|---|---|
| NFR-01 list/chi tiết p95 ≤ 300 ms @100 rps | Dapper một câu SQL (không N+1), index `(Status, CategoryId)`, giá, `PublishedAt`; cột `search vector` (tên kỹ thuật nội bộ, GIN) trên bản đã duyệt; Output Cache 30–60 s, xóa cache khi duyệt khóa |
| NFR-03 LCP ≤ 2,5 s, NFR-11 | SSR/ISR có revalidate, `next/image`, thumbnail cache qua Nginx, metadata riêng mỗi khóa |
| NFR-02 Paid → Enrollment ≤ 30 s p95 | Outbox thăm dò mỗi ~2 s, `FOR UPDATE SKIP LOCKED`, xử lý theo lô |
| NFR-04/05 | UPDATE có điều kiện + unique index; Paid và Outbox cùng transaction |
| NFR-20 video ≤ 3 s p95 | HLS segment ngắn (2–4 s), token ký kiểm tra không chạm DB, Nginx phục vụ file |
| NFR-12 | 1 instance; connection pool PostgreSQL; ffmpeg giới hạn số tiến trình song song để không chiếm CPU của API |
| Job hết hạn (FR-32/52) | Quét mỗi 30 s theo index `(Status, ExpiresAt)` |

## 6. Data model tổng quan

```mermaid
erDiagram
  User ||--o| InstructorProfile : "Instructor"
  InstructorProfile ||--o{ Course : sở_hữu
  Category ||--o{ Course : phân_loại
  Course ||--o{ Lesson : gồm
  Course ||--o{ LastApprovedVersion : snapshot
  Lesson ||--o| Video : có
  Video ||--o{ VideoErrorReport : báo_lỗi
  User ||--o| Cart : có
  Cart ||--o{ CartItem : gồm
  User ||--o{ Order : mua
  Order ||--|{ OrderItem : gồm
  Coupon ||--o{ Order : áp_dụng
  Coupon ||..o{ Cart : mã_đang_áp_không_FK
  Order ||--o{ Payment : nhận_tiền
  Payment ||--o| AmountDiscrepancy : sinh_ra
  Order ||--o{ AmountDiscrepancy : có
  Order ||--o{ OutboxMessage : phát_sự_kiện
  User ||--o{ Enrollment : học
  Course ||--o{ Enrollment : cấp_quyền
  OrderItem ||--o| RevenueShare : sinh_ra
  InstructorProfile ||--o{ RevenueShare : nhận
  InstructorProfile ||--o{ Payout : được_chi
```

Tên kỹ thuật nội bộ (không có trong glossary): `User` (tài khoản Identity; vai trò là role), `CartItem`, `OrderItem`, `OutboxMessage`, `TransactionReference` (mã giao dịch ngân hàng trong `Payment`), khóa idempotency của `Checkout`, cột search vector. `Balance` không có bảng: tính từ `RevenueShare` đã duyệt trừ `Payout`. `InstructorShareRate` nằm ở `InstructorProfile`; `DefaultShareRate` ở cấu hình. Mỗi `Payment` ghi một lần hook (kể cả lệch tiền).

## 7. Rủi ro kỹ thuật

**Trade-off / scale:**
- Cache và rate limit trong bộ nhớ: mất khi restart, scale ngang phải thêm Redis ([log](decision-logs/2026-11-11-cache-trong-bo-nho-khong-dung-redis.md)).
- Job ffmpeg và Outbox chạy chung process API: video nặng tranh CPU với request; tách worker khi cần.
- OpenIddict chung process: API sập là mất đăng nhập.
- Token phát video chia sẻ được trong thời hạn token; AES-128 không phải DRM.
- Full-text search cấu hình `simple` + `unaccent`: không có stemming tiếng Việt, xếp hạng chỉ ở mức cơ bản.
- `LastApprovedVersion`: file Video cũ giữ đến lần duyệt sau, tốn dung lượng.

**FR/NFR chưa đáp ứng hoặc đáp ứng không chắc chắn:**
- **NFR-14**: 1 VPS không HA; deploy gây ngắt ngắn; 99% đạt được nếu hạ tầng không hỏng.
- **NFR-19**: RTO 4 giờ dựa vào restore thủ công (pg_dump hằng ngày, đồng bộ thư mục Video và MinIO ra ngoài VPS); chưa thiết kế chi tiết, cần diễn tập và dung lượng video có thể lớn. Thuộc tài liệu deploy.
- **NFR-12 + NFR-20**: 500 người đồng thời xem video trên 1 VPS phụ thuộc băng thông máy chủ; chưa có số đo, kiến trúc không cam kết; hướng sau là CDN.
- **NFR-18**: hạn mức gói free của Resend (cần kiểm tra) có thể không đủ cho 10.000 tài khoản; email còn lại nằm trong Outbox và gửi trễ.
- **NFR-23**: upload 1 GB qua một request, không resume; mạng yếu có thể thất bại; kiến trúc không đảm bảo kết quả thử người dùng. Hướng: upload resumable (ví dụ tus).
- **FR-33 (PRD chưa nói)**: hủy đơn đã `Paid` thu hồi `Enrollment` nhưng `RevenueShare` đã sinh thì chưa có quy tắc (hủy khoản `PendingShare`? `Balance` có âm?). Chưa xử lý, cần chủ dự án quyết.
- **FR-12 (PRD chưa nói)**: payload hook, mã giao dịch ngân hàng và cộng dồn tiền chuyển bù nhiều lần chưa định nghĩa; hiện mỗi lần gọi xét riêng và lệch tiền chuyển `OnHold` cho Admin; cần chốt khi tích hợp đối tác thật.
- **NFR-11, NFR-16**: ngưỡng Lighthouse ≥ 90 và coverage 70% chỉ kiểm chứng được bằng đo/CI, kiến trúc tạo điều kiện chứ không bảo đảm.
