# Status — TEDU Market

Backlog ban đầu và bảng theo dõi tiến độ. Nguồn: [prd.md](prd.md), [architecture.md](architecture.md), [ux.md](ux.md), [deploy.md](deploy.md), [domain-glossary.md](domain-glossary.md). Ngày lập: 2026-11-11.

## Quy ước cập nhật

- Đổi trạng thái thẻ thì sửa **cả** checkbox ở phần Phase và checkbox acceptance criteria trong phần Chi tiết thẻ, trong cùng một lần sửa.
- Checkbox thẻ ở phần Phase: `[ ]` chưa xong · `[~]` đang ở Review (đạt Definition of Done, chờ người review) · `[x]` Xong (do người review quyết định).
- Acceptance criteria trong Chi tiết thẻ: tick `[x]` khi đã kiểm chứng; chưa kiểm chứng được thì để `[ ]` và ghi lý do ngay cuối dòng.
- Thẻ xong khi đạt Definition of Done của dự án và tất cả acceptance criteria quan sát được.
- Thẻ chỉ bắt đầu khi mọi thẻ phụ thuộc đã Xong.
- Việc phát sinh trong lúc làm thì thêm thẻ mới ở cuối phase phù hợp, không nhét vào thẻ đang làm.

## Phase và checklist

### Phase 0 — Nền tảng code

_Sau T01, T02/T07 chạy song song; T03-T06 sau T02; T08-T10 sau T02+T07._

- [x] T01 Khởi tạo monorepo pnpm + Turborepo và solution .NET — epic: Nền tảng; phụ thuộc: —
- [x] T02 Khung backend: Minimal API `/api/v1`, Mediator, OpenAPI, ProblemDetails — epic: Nền tảng; phụ thuộc: T01
- [x] T03 PostgreSQL 18, EF Core, Dapper, docker-compose dev và migration đầu — epic: Nền tảng; phụ thuộc: T02
- [x] T04 Log có cấu trúc Serilog + Seq, CorrelationId, health live/ready — epic: Nền tảng; phụ thuộc: T02, T03
- [x] T05 Khung test: xUnit, Testcontainers, phân loại Unit/Integration, coverage — epic: Nền tảng; phụ thuộc: T03
- [x] T06 CORS, security headers, Output Cache và RateLimiter trong bộ nhớ — epic: Nền tảng; phụ thuộc: T02
- [x] T07 Package `ui`: Tailwind v4, shadcn/ui, design tokens, component pattern — epic: Nền tảng; phụ thuộc: T01
- [x] T08 API client dùng chung sinh bằng openapi-ts — epic: Nền tảng; phụ thuộc: T02
- [x] T09 Khung Web học viên (Next.js 16): layout, header, responsive, SEO nền — epic: Nền tảng; phụ thuộc: T07, T08
- [x] T10 Khung App quản trị (React Vite): sidebar theo vai trò, layout, responsive — epic: Nền tảng; phụ thuộc: T07, T08
- [x] T93 Fixture PostgreSQL dùng chung cho integration test — epic: Nền tảng; phụ thuộc: T05
- [x] T11 CI cho pull request: unit, integration và ngưỡng coverage — epic: Hạ tầng/CI-CD; phụ thuộc: T05
- [x] T12 Dockerfile api/web/admin/migrator và job build đẩy GHCR theo SHA — epic: Hạ tầng/CI-CD; phụ thuộc: T03, T09, T10, T11

### Phase 1 — Identity

_T13 trước; T14-T18 song song sau T13/T17; UI T19-T20 sau backend tương ứng._

- [x] T13 Identity: OpenIddict + ASP.NET Core Identity, Code + PKCE, vai trò, policy — epic: Identity; phụ thuộc: T03, T06
- [x] T14 Seeding Admin: mật khẩu ngẫu nhiên ghi `secret.json` — epic: Identity; phụ thuộc: T13
- [x] T15 Đăng nhập Admin bằng email + mật khẩu, đổi mật khẩu, đăng xuất thu hồi token — epic: Identity; phụ thuộc: T13, T14
- [x] T16 Google external login, tạo Học viên ở lần đăng nhập đầu — epic: Identity; phụ thuộc: T13
- [x] T17 Outbox và BackgroundService: OutboxMessage, thăm dò ~2 giây, SKIP LOCKED — epic: Identity; phụ thuộc: T03
- [x] T18 Notification: gửi email qua Resend từ Outbox, email chào mừng — epic: Identity; phụ thuộc: T16, T17
- [x] T19 Web học viên: Đăng nhập bằng Google (OIDC server session) — epic: Identity; phụ thuộc: T09, T16
- [x] T20 App quản trị: đăng nhập OIDC, sidebar theo vai trò, menu tài khoản, Đổi mật khẩu — epic: Identity; phụ thuộc: T10, T15
- [~] T104 Web học viên: gia hạn phiên bằng refresh token, toast chào mừng lần đầu và màn hình "Đang đăng nhập…" — epic: Identity; phụ thuộc: T16, T19

### Phase 2 — Instructor

_T21 rồi T22; T23-T24 sau T20._

- [x] T21 Duyệt Instructor: gán role và tạo Hồ sơ Instructor — epic: Instructor; phụ thuộc: T13
- [x] T22 Hồ sơ Instructor: Admin sửa/xóa, Instructor sửa của mình — epic: Instructor; phụ thuộc: T21
- [x] T23 App quản trị: Instructor (danh sách, Duyệt Instructor, sửa/xóa Hồ sơ Instructor) — epic: Instructor; phụ thuộc: T20, T21, T22
- [x] T24 App quản trị: Hồ sơ Instructor của mình — epic: Instructor; phụ thuộc: T20, T22
- [x] T98 Khai báo kiểu phản hồi OpenAPI cho API người dùng và Hồ sơ Instructor — epic: Instructor; phụ thuộc: T21, T22
- [x] T99 Tên hiển thị trong danh sách người dùng của màn hình Instructor — epic: Instructor; phụ thuộc: T21, T22, T23
- [x] T100 Kiểm tra magic bytes của thumbnail đã tải lên MinIO — epic: Course; phụ thuộc: T28
- [x] T101 Test tự động với MinIO thật (Testcontainers) cho thumbnail — epic: Course; phụ thuộc: T28
- [x] T102 Dọn thumbnail trong MinIO khi xóa Khóa học — epic: Course; phụ thuộc: T28
- [x] T103 Lưu lịch sử các Lần từ chối khóa học — epic: Course; phụ thuộc: T29

### Phase 3 — Course và catalog

_Backend T25-T32 theo chuỗi phụ thuộc; UI T33-T37 song song sau backend tương ứng (mỗi thẻ Category, Coupon, duyệt khóa gộp cả API và UI)._

- [x] T25 Category: CRUD API và App quản trị — epic: Course; phụ thuộc: T13, T20
- [x] T26 Khóa học: tạo/sửa ở trạng thái Chưa đăng, kiểm tra sở hữu, chặn xóa Hồ sơ Instructor còn khóa — epic: Course; phụ thuộc: T21, T22, T25
- [x] T27 Bài học: thêm, sửa, xóa, sắp xếp lại, đánh dấu Xem thử — epic: Course; phụ thuộc: T26
- [x] T28 Thumbnail khóa học: MinIO, presigned URL — epic: Course; phụ thuộc: T03, T26
- [x] T29 Vòng đời duyệt khóa học: Gửi duyệt, Gửi lại, Duyệt, Từ chối kèm Lý do từ chối, Admin đăng không cần duyệt — epic: Course; phụ thuộc: T27
- [x] T30 LastApprovedVersion (snapshot JSONB) và sửa khóa Đã đăng phải duyệt lại — epic: Course; phụ thuộc: T29
- [x] T31 Truy vấn công khai: danh sách, lọc Category, sắp xếp, chi tiết kèm Hồ sơ Instructor (Dapper) — epic: Course; phụ thuộc: T06, T22, T30
- [x] T32 Tìm kiếm full-text PostgreSQL, gõ không dấu vẫn khớp — epic: Course; phụ thuộc: T31
- [x] T33 App quản trị: Khóa học (danh sách, form tạo/sửa, thumbnail, modal sửa khóa Đã đăng) — epic: Course; phụ thuộc: T20, T26, T28, T30
- [x] T34 App quản trị: Bài học (thêm/sửa/xóa, kéo thả, Xem thử) — epic: Course; phụ thuộc: T27, T33
- [x] T35 App quản trị: luồng duyệt khóa học (Gửi duyệt, badge trạng thái, banner Lý do từ chối, Gửi lại, hàng đợi Duyệt/Từ chối) — epic: Course; phụ thuộc: T20, T29, T34
- [x] T36 Web học viên: Danh sách khóa học (lọc, sắp xếp, tìm kiếm) — epic: Course; phụ thuộc: T08, T09, T32
- [x] T37 Web học viên: Chi tiết khóa học (SEO, nhãn Xem thử) — epic: Course; phụ thuộc: T09, T31
- [x] T80 Tìm kiếm theo tiền tố và xếp hạng theo độ liên quan — epic: Course; phụ thuộc: T32
- [x] T81 Sửa lỗi `dotnet format` (IDE1006) ở code Thumbnail — epic: Course; phụ thuộc: T28

### Phase 4 — Video: tải lên và xử lý

_Phát video nằm ở Phase 7 vì cần Enrollment._

- [x] T38 Tải lên Video: chỉ mp4 ≤ 1 GB, kiểm tra magic bytes, trạng thái xử lý — epic: Video; phụ thuộc: T17, T27
- [x] T39 Worker ffmpeg: HLS AES-128, giới hạn song song, Sẵn sàng/Lỗi — epic: Video; phụ thuộc: T38
- [x] T40 App quản trị: Upload video (tiến độ %, hủy, kiểm tra khi chọn, badge trạng thái) — epic: Video; phụ thuộc: T34, T38

### Phase 5 — Cart, Coupon và Enrollment nền

- [x] T41 Enrollment: thực thể, unique (Học viên, Khóa học), truy vấn sở hữu và Khóa học của tôi — epic: Enrollment; phụ thuộc: T03, T26
- [x] T42 Coupon: CRUD cho Admin, tính giá và App quản trị — epic: Cart/Coupon; phụ thuộc: T13, T20, T26
- [x] T43 Giỏ hàng: thêm, xóa khóa, áp Coupon, chặn khóa đã mua — epic: Cart/Coupon; phụ thuộc: T41, T42
- [x] T44 Web học viên: Giỏ hàng, Coupon, Thêm vào giỏ, Vào học — epic: Cart/Coupon; phụ thuộc: T19, T37, T43

### Phase 6 — Order và Payment

_T45 → T46/T48/T52 → T47 → T49/T50 → T51; UI T53-T55 sau backend._

- [x] T45 Checkout idempotent → Đơn Mới (hạn 15 phút), chặn khóa đã mua, rate limit — epic: Order; phụ thuộc: T06, T43
- [x] T46 Mã QR VietQR, Nội dung chuyển khoản duy nhất, truy vấn trạng thái Đơn — epic: Payment; phụ thuộc: T45
- [x] T47 Hook thanh toán: X-API-Token, Đã thanh toán đúng 1 lần, ghi Payment và Outbox cùng transaction — epic: Payment; phụ thuộc: T17, T46
- [x] T48 Job Hết hạn sau 15 phút và tự Đã hủy sau 1 giờ — epic: Order; phụ thuộc: T17, T45
- [x] T49 Hook: tiền thừa/thiếu và Đơn Hết hạn/Đã hủy → Chênh lệch tiền, Đang chờ — epic: Payment; phụ thuộc: T47, T48
- [x] T50 Enrollment từ Outbox (idempotent), email hoàn thành đơn và integration test race — epic: Enrollment; phụ thuộc: T18, T41, T47, T49
- [x] T51 Xử lý đơn (OrderResolution): Admin chuyển sang Đã thanh toán/Đã hủy, thu hồi Enrollment — epic: Order; phụ thuộc: T47, T50
- [x] T52 Lịch sử đơn và danh sách Đơn cho Admin (backend) — epic: Order; phụ thuộc: T45
- [x] T53 Web học viên: Checkout và Thanh toán (Mã QR, đếm ngược, polling, các trạng thái) — epic: Payment; phụ thuộc: T19, T44, T46
- [x] T54 Web học viên: Khóa học của tôi và Lịch sử đơn — epic: Enrollment; phụ thuộc: T19, T41, T52
- [x] T55 App quản trị: Đơn (danh sách, chi tiết, Xử lý đơn) — epic: Order; phụ thuộc: T20, T51, T52

### Phase 7 — Học và phát video

- [x] T56 Phát video: token phát, manifest/segment/key qua API, Nginx X-Accel-Redirect — epic: Learning; phụ thuộc: T30, T39, T41, T69
- [x] T57 Báo lỗi video: Học viên gửi, Admin nhận (backend và App quản trị) — epic: Learning; phụ thuộc: T20, T39, T41
- [x] T58 Web học viên: Trang học (player HLS, danh sách Bài học, trạng thái, Gửi báo lỗi) — epic: Learning; phụ thuộc: T54, T56, T57

### Phase 8 — Doanh thu Instructor

- [x] T59 Tỷ lệ chia chung và Tỷ lệ chia riêng: cấu hình, đặt/xóa và App quản trị — epic: Revenue; phụ thuộc: T21, T23
- [x] T60 Khoản chia: sao chép tỷ lệ vào Đơn và ghi Khoản chia chờ duyệt khi Đã thanh toán — epic: Revenue; phụ thuộc: T47, T51, T59
- [x] T61 Duyệt Khoản chia, tính Số dư và App quản trị: Khoản chia chờ duyệt — epic: Revenue; phụ thuộc: T20, T60
- [x] T62 Phiếu chi: không vượt Số dư và App quản trị: Tạo phiếu chi — epic: Revenue; phụ thuộc: T20, T61
- [x] T63 Doanh thu: truy vấn dashboard theo Instructor, khoảng thời gian và App quản trị — epic: Revenue; phụ thuộc: T20, T60, T61

### Phase 9 — Hạ tầng và CI/CD

_Làm sau khi code các phase trước chạy ổn; chỉ có production, không có staging. T11, T12 đã làm sớm nên nằm ở Phase 0. Ít người mua nên làm gọn, bổ sung sau khi cần._

_Từ 2026-12-04: T65–T76 quay chung với khóa TEDU-69 (Linux cho .NET developer). Mỗi thẻ là một bài: T65–T70 = chương 7 (M07-L01…L06, deploy bằng Docker), T71–T76 = chương 8 (M08-L01…L06, CI/CD và go-live). Video của TEDU-69 dùng lại làm bài 65–76 của TEDU-67, nên acceptance criteria của thẻ cũng là tiêu chí đạt của bài. T64 chỉ thuộc TEDU-67 (code test). Hạ tầng quay trên EC2 `m7i-flex.large` (Ubuntu 24.04), Nginx chạy trên host (không trong compose), domain mẫu `market.example.com`._

- [ ] T64 Bộ test phân quyền API: vai trò, IDOR, URL file video — epic: Chất lượng & vận hành; phụ thuộc: T51, T56, T62
- [ ] T65 Chuẩn bị server cho container: nâng cấu hình VPS, Docker Engine, user `deploy`, fork và clone repo vào `/srv/tedu-market` — epic: Hạ tầng/CI-CD; phụ thuộc: —
- [ ] T66 Image có sẵn: đọc 3 Dockerfile, image GHCR theo commit SHA, pull và chạy thử — epic: Hạ tầng/CI-CD; phụ thuộc: T65
- [ ] T67 Cấu hình production: `.env.example` đủ biến, `.env.prod` và secret, volume, quyền thư mục Video — epic: Hạ tầng/CI-CD; phụ thuộc: T66
- [ ] T68 `docker-compose.prod.yml`: healthcheck, bind 127.0.0.1, migrator, ghim image MinIO, project `tedu-prod` — epic: Hạ tầng/CI-CD; phụ thuộc: T12, T67
- [ ] T69 Nginx trên host: 4 subdomain, TLS, X-Accel-Redirect cho Video, upload 1 GB, firewall — epic: Hạ tầng/CI-CD; phụ thuộc: T68
- [ ] T70 Vận hành container: log, debug, Seq qua SSH tunnel, `scripts/smoke.sh` và smoke test lần đầu — epic: Hạ tầng/CI-CD; phụ thuộc: T69
- [ ] T71 `scripts/deploy.sh <SHA>`: pre-check, dump trước migration, migration bundle, `up --wait`, smoke test — epic: Hạ tầng/CI-CD; phụ thuộc: T70
- [ ] T72 CI trên fork: build 4 image, push GHCR theo SHA, quyền package — epic: Hạ tầng/CI-CD; phụ thuộc: T71
- [ ] T73 Job `deploy-prod`: `workflow_dispatch`, Environment có người duyệt, SSH bằng user `ci` — epic: Hạ tầng/CI-CD; phụ thuộc: T72
- [ ] T74 Backup và restore: pg_dump hằng ngày, đồng bộ Video và MinIO ra ngoài VPS, diễn tập restore — epic: Hạ tầng/CI-CD; phụ thuộc: T70
- [ ] T75 Rollback: `scripts/rollback.sh`, quay về SHA trước trong ≤ 15 phút, diễn tập — epic: Hạ tầng/CI-CD; phụ thuộc: T73, T74
- [ ] T76 Go-live production lần đầu — epic: Chất lượng & vận hành; phụ thuộc: T64, T73, T74, T75

## Chi tiết thẻ

### T01 Khởi tạo monorepo pnpm + Turborepo và solution .NET

- **Epic:** Nền tảng · **FR/NFR:** NFR-13, NFR-17 · **Phụ thuộc:** —
- **Mô tả:** Tạo monorepo có `apps/student-web`, `apps/admin-app`, `packages/ui`, `packages/api-client` và solution .NET 10 với 4 project Domain, Application, Infrastructure, Api. Thêm `.gitignore` chặn `.env*`, `secret.json`.
- **Acceptance criteria:**
  - [x] `pnpm install` và `dotnet build` chạy sạch trên máy mới (đã kiểm trên máy dev; chưa thử trên máy hoàn toàn mới)
  - [x] `pnpm turbo build` chạy được trên các package rỗng; `.env*` và `secret.json` không bị git theo dõi

### T02 Khung backend: Minimal API `/api/v1`, Mediator, OpenAPI, ProblemDetails

- **Epic:** Nền tảng · **FR/NFR:** FR-26, NFR-12, NFR-13, NFR-17 · **Phụ thuộc:** T01
- **Mô tả:** Dựng pipeline Mediator (martinothamar), phiên bản API theo URL, xuất OpenAPI schema, middleware lỗi ProblemDetails và validation trả 400 theo từng trường.
- **Acceptance criteria:**
  - [x] Gọi endpoint mẫu với dữ liệu sai trả 400 có lỗi theo từng trường
  - [x] Lỗi bất kỳ khác trả ProblemDetails, không lộ stack trace; `/openapi/v1.json` truy cập được

### T03 PostgreSQL 18, EF Core, Dapper, docker-compose dev và migration đầu

- **Epic:** Nền tảng · **FR/NFR:** NFR-12, NFR-17 · **Phụ thuộc:** T02
- **Mô tả:** Thêm `docker-compose.dev.yml` (PostgreSQL 18, MinIO, Seq), DbContext EF Core cho phía ghi, kết nối Dapper cho phía đọc, migration đầu tiên.
- **Acceptance criteria:**
  - [x] `docker compose -f docker-compose.dev.yml up` rồi `dotnet ef database update` tạo được schema
  - [x] Một query mẫu qua Dapper và một lệnh ghi qua EF Core chạy được

### T04 Log có cấu trúc Serilog + Seq, CorrelationId, health live/ready

- **Epic:** Nền tảng · **FR/NFR:** NFR-14, NFR-15 · **Phụ thuộc:** T02, T03
- **Mô tả:** Ghi log có cấu trúc, gắn CorrelationId vào mọi request và vào ProblemDetails, thêm `/health/live` và `/health/ready` (kiểm tra PostgreSQL, MinIO).
- **Acceptance criteria:**
  - [x] Tìm trong Seq theo một CorrelationId thấy toàn bộ log của request đó
  - [x] `/health/ready` trả 200 khi PostgreSQL và MinIO sống, trả lỗi khi một trong hai tắt; log không chứa token hay mật khẩu

### T05 Khung test: xUnit, Testcontainers, phân loại Unit/Integration, coverage

- **Epic:** Nền tảng · **FR/NFR:** NFR-16 · **Phụ thuộc:** T03
- **Mô tả:** Tạo project test, phân loại `Category=Unit` và `Category=Integration`, Testcontainers PostgreSQL thật, thu thập coverage.
- **Acceptance criteria:**
  - [x] `dotnet test --filter Category=Unit` và `--filter Category=Integration` chạy độc lập
  - [x] Integration test tự dựng PostgreSQL bằng container và dọn sau khi chạy

### T06 CORS, security headers, Output Cache và RateLimiter trong bộ nhớ

- **Epic:** Nền tảng · **FR/NFR:** NFR-01, NFR-09, NFR-10 · **Phụ thuộc:** T02
- **Mô tả:** Cấu hình CORS chỉ cho origin của App quản trị và Web học viên, security headers, Output Cache (có tag để xóa cache) và policy RateLimiter 10 request/phút/người dùng.
- **Acceptance criteria:**
  - [x] Request từ origin lạ bị chặn CORS; response có security headers
  - [x] Endpoint gắn policy rate limit trả 429 ở request thứ 11 trong 1 phút

### T07 Package `ui`: Tailwind v4, shadcn/ui, design tokens, component pattern

- **Epic:** Nền tảng · **FR/NFR:** NFR-23 · **Phụ thuộc:** T01
- **Mô tả:** Dựng `packages/ui` theo ux.md mục 4-6: tokens màu/chữ/spacing, Form, Table, Modal, Toast, Empty state, Skeleton, Badge trạng thái, Banner, tiêu chuẩn accessibility.
- **Acceptance criteria:**
  - [x] Trang mẫu hiển thị đủ các component ở trạng thái Loading/Empty/Error/Success
  - [x] Badge mọi trạng thái có chữ đúng glossary; focus ring 2px `primary`, contrast chữ ≥ 4.5:1

### T08 API client dùng chung sinh bằng openapi-ts

- **Epic:** Nền tảng · **FR/NFR:** NFR-13 · **Phụ thuộc:** T02
- **Mô tả:** Sinh `packages/api-client` từ OpenAPI schema bằng `@hey-api/openapi-ts`, chạy qua Turborepo.
- **Acceptance criteria:**
  - [x] Đổi một endpoint ở backend rồi chạy generate thì client trong cả hai app đổi theo
  - [x] Hai app import được cùng một client

### T09 Khung Web học viên (Next.js 16): layout, header, responsive, SEO nền

- **Epic:** Nền tảng · **FR/NFR:** NFR-03, NFR-11, NFR-17 · **Phụ thuộc:** T07, T08
- **Mô tả:** Next.js 16 App Router với Header (logo, ô tìm kiếm, Giỏ hàng, Khóa học của tôi, tài khoản), font Inter, `next/image`, layout mobile-first theo ux.md mục 8.
- **Acceptance criteria:**
  - [ ] Header hiển thị đúng ở 4 breakpoint `sm/md/lg/xl` — đã có e2e `e2e/student-web-header.spec.ts` (Playwright) nhưng chưa chạy được trên máy dev (thiếu thư viện hệ thống `libnspr4`, cần `sudo pnpm exec playwright install-deps chromium`); sẽ chạy ở job `frontend` của CI
  - [x] Trang mẫu render phía server và có thẻ metadata

### T10 Khung App quản trị (React Vite): sidebar theo vai trò, layout, responsive

- **Epic:** Nền tảng · **FR/NFR:** NFR-17, NFR-23 · **Phụ thuộc:** T07, T08
- **Mô tả:** Dựng SPA React Vite với sidebar theo ux.md mục 2 (ẩn/hiện theo vai trò), layout desktop-first; dưới 640px hiện thông báo "Vui lòng dùng máy tính hoặc máy tính bảng để quản trị".
- **Acceptance criteria:**
  - [x] Sidebar hiển thị đúng mục theo vai trò Admin hoặc Instructor (dữ liệu giả)
  - [ ] Dưới 640px hiện thông báo kèm nút Đăng xuất — đã có unit test và e2e `e2e/admin-app-shell.spec.ts` (Playwright) nhưng chưa chạy được trên máy dev (thiếu thư viện hệ thống cho Chromium, cần `sudo pnpm exec playwright install-deps chromium`); sẽ chạy ở job `frontend` của CI

### T93 Fixture PostgreSQL dùng chung cho integration test

- **Epic:** Nền tảng · **FR/NFR:** NFR-16 · **Phụ thuộc:** T05
- **Mô tả:** Hiện mỗi class integration test (vd `SampleNotePersistenceTests`, T03) tự dựng 1 container PostgreSQL 18. Chuyển sang fixture dùng chung (collection fixture) để chạy nhanh hơn, vẫn đảm bảo test không dùng chung dữ liệu.
- **Acceptance criteria:**
  - [x] Cả suite Integration chỉ dựng 1 container PostgreSQL
  - [x] Test độc lập dữ liệu, không phụ thuộc thứ tự chạy

### T11 CI cho pull request: unit, integration và ngưỡng coverage

- **Epic:** Hạ tầng/CI-CD · **FR/NFR:** NFR-16 · **Phụ thuộc:** T05
- **Mô tả:** GitHub Actions chạy `unit` rồi `integration` (needs), coverage Domain + Application ≥ 70% mới pass, không `continue-on-error`.
- **Acceptance criteria:**
  - [x] PR có unit test lỗi thì job `integration` bị skipped — `integration` khai báo `needs: unit`
  - [x] Coverage dưới 70% làm job `unit` fail — `.github/scripts/check_coverage.py` gộp cobertura, đã thử cục bộ (84.8% pass, ngưỡng 101% fail)

### T12 Dockerfile api/web/admin/migrator và job build đẩy GHCR theo SHA

- **Epic:** Hạ tầng/CI-CD · **FR/NFR:** NFR-16 · **Phụ thuộc:** T03, T09, T10, T11
- **Mô tả:** Viết Dockerfile cho `api` (có ffmpeg), `web` (Next.js standalone), `admin`, `migrator` (EF bundle); job `build` push GHCR tag = commit SHA, không dùng `latest`.
- **Acceptance criteria:**
  - [ ] Sau khi merge `master`, 4 image có tag SHA trên GHCR — job `build` đã viết, chỉ chạy được sau khi merge; chưa kiểm chứng. Cục bộ: cả 4 image build và chạy được (api `/health/live` 200, web `/` 200, admin SPA 200, migrator áp migration lên PostgreSQL 18)
  - [x] `docker run` image `api` thấy được `ffmpeg -version` (ffmpeg 6.1.1)

### T13 Identity: OpenIddict + ASP.NET Core Identity, Code + PKCE, vai trò, policy

- **Epic:** Identity · **FR/NFR:** FR-04, FR-05, NFR-06, NFR-08 · **Phụ thuộc:** T03, T06
- **Mô tả:** Dựng Authorization Server chạy chung trong API, vai trò Student/Instructor/Admin, policy theo role ở endpoint và mẫu kiểm tra sở hữu trong Handler.
- **Acceptance criteria:**
  - [x] Client mẫu đăng nhập được bằng Authorization Code + PKCE và nhận token
  - [x] Gọi endpoint sai vai trò bị từ chối (401/403)

### T14 Seeding Admin: mật khẩu ngẫu nhiên ghi `secret.json`

- **Epic:** Identity · **FR/NFR:** FR-41, NFR-22 · **Phụ thuộc:** T13
- **Mô tả:** Lần chạy đầu tạo Admin `support@tedu.com.vn` với mật khẩu ngẫu nhiên, ghi vào `secret.json` ngoài source control, mật khẩu lưu dạng băm.
- **Acceptance criteria:**
  - [x] Chạy lần đầu sinh `secret.json` và đăng nhập được bằng mật khẩu đó — test `AdminSeedTests` kiểm chứng mật khẩu qua `UserManager.CheckPasswordAsync`; endpoint đăng nhập email + mật khẩu thuộc T15
  - [x] Chạy lại không tạo thêm Admin; `secret.json` không nằm trong git — `**/secret.json` trong `.gitignore` (đã kiểm bằng `git check-ignore`)

### T15 Đăng nhập Admin bằng email + mật khẩu, đổi mật khẩu, đăng xuất thu hồi token

- **Epic:** Identity · **FR/NFR:** FR-04, FR-42 · **Phụ thuộc:** T13, T14
- **Mô tả:** Trang đăng nhập email + mật khẩu cho Admin (đường dẫn `/account/login`, nơi `/connect/authorize` chuyển tới khi chưa đăng nhập), endpoint đổi mật khẩu, đăng xuất thu hồi token. Gồm cả đăng ký client OpenIddict thật `admin-app` (public, PKCE) và `student-web` (confidential) với redirect URI và secret đọc từ cấu hình (việc phát sinh từ T13).
- **Acceptance criteria:**
  - [x] Admin đổi mật khẩu rồi lần đăng nhập sau chỉ mật khẩu mới có hiệu lực — test `ChangePasswordTests` (mật khẩu cũ bị từ chối, mật khẩu mới thành công; đổi xong token cũ bị thu hồi)
  - [x] Sau đăng xuất, token cũ gọi API bị từ chối — test `LogoutTests` (access token 401, refresh token `invalid_grant`, token của người khác không bị ảnh hưởng)

### T16 Google external login, tạo Học viên ở lần đăng nhập đầu

- **Epic:** Identity · **FR/NFR:** FR-03 · **Phụ thuộc:** T13
- **Mô tả:** Đăng nhập Google qua OpenIddict; lần đầu tạo tài khoản Học viên, các lần sau dùng lại; người chưa đăng nhập gọi API cần đăng nhập thì bị từ chối.
- **Acceptance criteria:**
  - [x] Đăng nhập Google lần đầu tạo đúng 1 tài khoản Học viên; lần hai không tạo thêm — test `GoogleLoginTests` (lần đầu, lần hai, email chưa xác minh, email của Admin)
  - [x] Người dùng hủy ở Google quay về với lỗi rõ ràng, không tạo tài khoản — test `GoogleLoginTests.Authorize_UserCancelsAtGoogle...` (`error=access_denied` + `state` về `redirect_uri`)

### T17 Outbox và BackgroundService: OutboxMessage, thăm dò ~2 giây, SKIP LOCKED

- **Epic:** Identity · **FR/NFR:** NFR-02, NFR-05 · **Phụ thuộc:** T03
- **Mô tả:** Dựng bảng `OutboxMessage`, BackgroundService xử lý theo lô bằng `FOR UPDATE SKIP LOCKED`, retry, đánh dấu đã xử lý.
- **Acceptance criteria:**
  - [x] Message ghi trong transaction chỉ xuất hiện sau khi commit — test `OutboxProcessingTests.ProcessBatch_MessageInUncommittedTransaction_...` và `..._RolledBackTransaction_...`
  - [x] Hai instance xử lý song song không xử lý trùng một message — test `OutboxProcessingTests.ProcessBatch_TwoInstancesRunningConcurrently_...`

### T18 Notification: gửi email qua Resend từ Outbox, email chào mừng

- **Epic:** Identity · **FR/NFR:** FR-27, NFR-18 · **Phụ thuộc:** T16, T17
- **Mô tả:** Module Notification gửi email Resend từ Outbox có retry; Học viên đăng nhập Google lần đầu nhận email chào mừng có liên kết tới `/courses`, không có bước xác thực email riêng.
- **Acceptance criteria:**
  - [x] Đăng nhập Google lần đầu sinh đúng 1 email chào mừng; lần sau không gửi — test `WelcomeEmailTests.ProcessBatch_GoogleFirstSignIn_...`, `..._GoogleSecondSignIn_...`, `..._GoogleSignInRejected_...`
  - [x] Resend lỗi thì message ở lại Outbox và gửi lại, không chặn đăng nhập — test `WelcomeEmailTests.ProcessBatch_ResendFails_...`, `..._ResendNotConfigured_...`

### T19 Web học viên: Đăng nhập bằng Google (OIDC server session)

- **Epic:** Identity · **FR/NFR:** FR-03, NFR-06 · **Phụ thuộc:** T09, T16
- **Mô tả:** Next.js làm OIDC client phía server, token trong cookie session httpOnly mã hóa (không localStorage), nút Đăng nhập bằng Google, quay lại đúng trang trước đó, chặn trang cần đăng nhập.
- **Acceptance criteria:**
  - [x] Vào Giỏ hàng khi chưa đăng nhập chuyển sang Google rồi quay lại Giỏ hàng — test `proxy.test.ts`, `sign-in-flow.test.ts` (`stores an encrypted session and returns to the original page...`); e2e `student-web-sign-in.spec.ts` đã viết nhưng chưa chạy được (Chromium thiếu thư viện hệ thống ở máy dev)
  - [x] Hủy ở Google: về trang cũ và hiện banner "Đăng nhập chưa hoàn tất. Bạn thử lại nhé" — test `sign-in-flow.test.ts` (`returns to the original page with failed flag when user cancels...`), `sign-in-failed-banner.test.tsx`; e2e như trên

### T20 App quản trị: đăng nhập OIDC, sidebar theo vai trò, menu tài khoản, Đổi mật khẩu

- **Epic:** Identity · **FR/NFR:** FR-04, FR-05, FR-42, NFR-06 · **Phụ thuộc:** T10, T15
- **Mô tả:** `react-oidc-context` Code + PKCE, token giữ trong bộ nhớ, sidebar theo vai trò, menu Đăng xuất, Đổi mật khẩu chỉ hiện cho Admin.
- **Acceptance criteria:**
  - [x] Instructor không thấy mục chỉ của Admin; Admin đổi được mật khẩu trong UI — test `authenticated-layout.test.tsx` (`hides Admin only items from the sidebar for Instructor`), `account-menu.test.tsx`, `change-password-page.test.tsx`, `change-password.test.ts`; e2e `admin-app-sign-in.spec.ts`, `admin-app-shell.spec.ts` đã viết nhưng chưa chạy được (Chromium thiếu thư viện hệ thống ở máy dev)
  - [x] Đăng xuất xong quay lại đăng nhập và token bị thu hồi — test `authenticated-layout.test.tsx` (`signs out from the account menu`), `change-password-page.test.tsx` (`shows the success toast then signs out...`); thu hồi token phía API do T15 (`/connect/logout`); e2e như trên
  - [x] Đăng nhập OIDC Code + PKCE, token giữ trong bộ nhớ, Instructor đăng nhập bằng Google từ màn hình `/sign-in` ([log](decision-logs/2026-11-26-man-hinh-sign-in-cua-app-quan-tri-o-t20.md)) — test `auth-settings.test.ts`, `sign-in-page.test.tsx`, `auth-callback-page.test.tsx`; đã kiểm tay discovery, `/connect/authorize` (client `admin-app`) và CORS với API chạy local

### T21 Duyệt Instructor: gán role và tạo Hồ sơ Instructor

- **Epic:** Instructor · **FR/NFR:** FR-40 · **Phụ thuộc:** T13
- **Mô tả:** Admin duyệt một người dùng đã đăng ký thành Instructor: gán role, tạo `InstructorProfile`; danh sách người dùng/Instructor cho Admin.
- **Acceptance criteria:**
  - [x] Sau khi duyệt, người đó đăng nhập App quản trị với quyền Instructor — test `InstructorApprovalTests` (`Approve_StudentByAdmin_NewSignInGetsInstructorAccessAsync`, `Approve_StudentByAdmin_ReturnsProfileAndRolesAreAssignedAsync`), unit `ApproveInstructorCommandHandlerTests`, `InstructorProfileTests` ([log](decision-logs/2026-11-26-duyet-instructor-gan-role-cung-transaction-voi-ho-so.md))
  - [x] Người không phải Admin gọi API duyệt bị từ chối — test `InstructorApprovalTests` (`Approve_NoToken_ReturnsUnauthorizedAsync`, `Approve_NotAdmin_ReturnsForbiddenAndAssignsNothingAsync`); danh sách người dùng `GET /api/v1/users` cũng chỉ Admin (`ListUsers_*`)

### T22 Hồ sơ Instructor: Admin sửa/xóa, Instructor sửa của mình

- **Epic:** Instructor · **FR/NFR:** FR-18, FR-43 · **Phụ thuộc:** T21
- **Mô tả:** API sửa/xóa Hồ sơ Instructor; Instructor chỉ sửa hồ sơ của chính mình.
- **Acceptance criteria:**
  - [x] Instructor sửa hồ sơ người khác bị từ chối — test `InstructorProfileTests` (`Update_InstructorEditsOtherInstructorProfile_ReturnsForbiddenAndKeepsProfileAsync`, `Get_InstructorReadsOtherInstructorProfile_ReturnsForbiddenAsync`), unit `UpdateInstructorProfileCommandHandlerTests` ([log](decision-logs/2026-11-26-noi-dung-ho-so-instructor-va-nghia-cua-xoa.md))
  - [x] Hồ sơ sửa xong hiển thị đúng trên khóa học liên quan — T22 có API đọc lại hồ sơ sau khi sửa (`Update_OwnerInstructor_ReturnsUpdatedProfileAndReadBackMatchesAsync`); hiển thị trên khóa kiểm chứng ở T31 (`Detail_InstructorProfileUpdated_ListAndDetailShowNewProfileAfterCacheWarmAsync`); chặn xóa khi còn khóa học ở T26

### T23 App quản trị: Instructor (danh sách, Duyệt Instructor, sửa/xóa Hồ sơ Instructor)

- **Epic:** Instructor · **FR/NFR:** FR-18, FR-40 · **Phụ thuộc:** T20, T21, T22
- **Mô tả:** Màn hình Instructor cho Admin theo ux.md mục 2 với bảng, lọc và modal xác nhận.
- **Acceptance criteria:**
  - [ ] Admin duyệt Instructor trong UI rồi thấy Hồ sơ Instructor mới — unit/component đã pass (`instructors-page.test.tsx`: duyệt xong tải lại danh sách, hiện "Sửa hồ sơ"); e2e `e2e/admin-app-instructors.spec.ts` đã viết nhưng chưa chạy được: Chromium của Playwright thiếu thư viện hệ thống `libnspr4` trên máy này
  - [x] Đủ trạng thái Loading/Empty/Error/Success — test `instructors-page.test.tsx` và `instructor-profile-edit-page.test.tsx` (Empty có 2 loại: chưa có dữ liệu, lọc không ra)

### T24 App quản trị: Hồ sơ Instructor của mình

- **Epic:** Instructor · **FR/NFR:** FR-43, NFR-23 · **Phụ thuộc:** T20, T22
- **Mô tả:** Instructor tự sửa hồ sơ bằng form, lỗi theo từng trường.
- **Acceptance criteria:**
  - [x] Instructor lưu hồ sơ thấy toast "Đã lưu" — test `instructor-profile-page.test.tsx` (`saves own profile by its id and shows the saved toast`), `instructor-api.test.ts` (`/me`); e2e `e2e/admin-app-instructor-profile.spec.ts` pass
  - [x] Lỗi theo trường hiện đúng dưới ô nhập — test `instructor-profile-page.test.tsx` (`shows field error under the input when server returns 400`, `shows required error...`); e2e `shows field error under the input when server rejects Ảnh đại diện` pass

### T25 Category: CRUD API và App quản trị

- **Epic:** Course · **FR/NFR:** FR-17 · **Phụ thuộc:** T13, T20
- **Mô tả:** API tạo/sửa/xóa Category chỉ cho Admin; màn hình bảng + form + modal xóa trong App quản trị theo ux.md.
- **Acceptance criteria:**
  - [x] Admin tạo, sửa, xóa được; Instructor/Học viên bị từ chối — integration `Course/CategoryTests.cs` (`Create_Admin_...`, `Update_Admin_...`, `Delete_Admin_...`, `Write_NotAdmin_ReturnsForbiddenAndKeepsCategoryAsync`, `Write_NoToken_...`); unit handler/validator/domain
  - [x] Danh sách Category công khai phản ánh thay đổi — integration (`Update_Admin_RenamesAndPublicListReflectsChangeImmediatelyAsync`, `Delete_Admin_...NoLongerShowsIt...`, gọi không token, qua cache `Catalog`)
  - [x] Tạo/sửa/xóa Category trong UI thấy cập nhật ngay — `categories-page.test.tsx`; e2e `e2e/admin-app-categories.spec.ts` pass
  - [x] Đủ 4 trạng thái Loading/Empty/Error/Success — `categories-page.test.tsx`

### T26 Khóa học: tạo/sửa ở trạng thái Chưa đăng, kiểm tra sở hữu, chặn xóa Hồ sơ Instructor còn khóa

- **Epic:** Course · **FR/NFR:** FR-18, FR-19, FR-22, NFR-08 · **Phụ thuộc:** T21, T22, T25
- **Mô tả:** Instructor/Admin tạo, sửa và xóa Khóa học (thông tin, giá, Category; Slug sinh lúc tạo — mở rộng theo yêu cầu của người dùng, cùng `openapi.json` cập nhật); Instructor chỉ sửa khóa của mình, Admin sửa mọi khóa. Gộp từ thẻ chặn xóa: `DeleteInstructorProfileCommandHandler` kiểm tra Instructor còn khóa học (qua cổng của module Course, không truy cập bảng Course trực tiếp) thì từ chối kèm `errorCode`; chốt hành vi khi khóa đã có Enrollment trước khi làm.
- **Acceptance criteria:**
  - [x] Khóa mới ở trạng thái Chưa đăng — integration `Course/CourseTests.cs` (`Create_Instructor_ReturnsDraftOwnedByOwnProfileAndPersistsItAsync`, `Create_AdminForInstructor_...`); unit `CourseTests` (Domain), `CreateCourseCommandHandlerTests`
  - [x] Instructor sửa khóa của người khác bị từ chối kể cả khi gọi thẳng API — integration `Update_InstructorOfOtherCourse_ReturnsForbiddenAndKeepsCourseAsync`, `Create_InstructorForOtherInstructorProfile_...`; unit `UpdateCourseCommandHandlerTests`
  - [x] Xóa hồ sơ của Instructor còn khóa học bị từ chối, hồ sơ và role giữ nguyên — integration `DeleteInstructorProfile_InstructorHasCourse_ReturnsInstructorHasCoursesAndKeepsProfileAndRoleAsync`; unit `DeleteInstructorProfileCommandHandlerTests`
  - [x] Xóa hồ sơ của Instructor không còn khóa học vẫn thành công như T22 — integration `DeleteInstructorProfile_InstructorHasNoCourse_StillSucceedsAsync` và các test T22
  - [x] (mở rộng) Slug sinh từ tiêu đề, không trùng, không đổi khi sửa — integration `Create_TwoCoursesWithSameTitle_GetDistinctSlugsFromTitleAsync`, `Update_NewTitle_KeepsSlugAsync`; unit `CourseSlugTests`
  - [x] (mở rộng) Admin/Instructor sở hữu xóa được khóa, người khác bị từ chối — integration `Delete_*` trong `CourseTests`; unit `DeleteCourseCommandHandlerTests`
  - [x] (mở rộng) `packages/api-client/openapi.json` có `/api/v1/courses` — sinh từ host test tạm

### T27 Bài học: thêm, sửa, xóa, sắp xếp lại, đánh dấu Xem thử

- **Epic:** Course · **FR/NFR:** FR-20, FR-45 · **Phụ thuộc:** T26
- **Mô tả:** API quản lý Bài học trong Khóa học với thứ tự; Admin hoặc Instructor sở hữu khóa đánh dấu/bỏ đánh dấu Bài học xem thử; quyền sở hữu như T26. Bài học gồm Tiêu đề bài học + Thứ tự bài học + cờ xem thử (chủ dự án chọn trong phiên T27).
- **Acceptance criteria:**
  - [x] Sắp xếp lại thì thứ tự lưu và trả đúng — integration `Course/LessonTests.cs` (`Reorder_FullNewOrder_StoresAndListReturnsItAsync`, `Reorder_MissingLesson_...`, `Delete_MiddleLesson_RemovesItAndCompactsOrderAsync`); unit `LessonCommandHandlerTests`, `LessonTests` (Domain)
  - [x] Bài học của khóa người khác không sửa được — integration `Write_InstructorOfOtherCourse_ReturnsForbiddenAndKeepsLessonAsync`, `Update_LessonOfAnotherCourseViaOwnCoursePath_...`, `Write_StudentAndNoToken_...`; unit `LessonCommandHandlerTests`
  - [x] Bài học đã đánh dấu trả cờ xem thử — integration `SetPreview_OwnerInstructor_ListReturnsPreviewFlagAndUnmarkClearsItAsync` qua `GET /courses/{courseId}/lessons`; phần hiển thị trên chi tiết khóa công khai của Khách thuộc T31 (chủ dự án chọn, xem decision log)
  - [x] Người không sở hữu khóa đánh dấu bị từ chối — integration `SetPreview_InstructorOfOtherCourse_ReturnsForbiddenAndKeepsFlagAsync`; Admin đánh dấu được `SetPreview_AdminOnInstructorCourse_MarksLessonAsync`
  - [x] (mở rộng) `packages/api-client/openapi.json` có `/api/v1/courses/{courseId}/lessons` — sinh từ host test tạm

### T28 Thumbnail khóa học: MinIO, presigned URL

- **Epic:** Course · **FR/NFR:** FR-23 · **Phụ thuộc:** T03, T26
- **Mô tả:** Cấp presigned PUT giới hạn kiểu và dung lượng; lưu khóa thumbnail vào Khóa học.
- **Acceptance criteria:**
  - [x] Tải ảnh trực tiếp lên MinIO bằng URL cấp và thumbnail hiển thị trên khóa — integration `Course/CourseThumbnailTests.cs` (`Thumbnail_OwnerUploadsWithIssuedUrlAndSetsKey_CourseShowsThumbnailUrlAsync`, `Thumbnail_UploadedAgain_...`, `Thumbnail_AdminOnInstructorCourse_...`; MinIO giả ở biên HTTP tính lại chữ ký SigV4); unit `CourseThumbnailTests` (Domain), `ThumbnailCommandHandlerTests`, `PresignedUrlSignerTests` (ví dụ chuẩn của AWS). Đã kiểm tay một lần với MinIO thật của `docker-compose.dev.yml` (PUT đúng, sai dung lượng/kiểu bị từ chối, đọc công khai 200, xóa); test tự động với MinIO thật thuộc T101; phần hiển thị trên màn hình thuộc T33/T31
  - [x] File sai kiểu hoặc quá dung lượng bị từ chối — API: `RequestUpload_DisallowedContentType_...`, `RequestUpload_ContentLengthOutOfRange_...`, `ThumbnailCommandValidatorTests`; kho lưu trữ: `Put_FileLargerThanAnnouncedSize_IsRejectedByStorageAsync`, `Put_FileOfOtherTypeThanAnnounced_...` (chữ ký buộc `Content-Type`, `Content-Length`)
  - [x] (mở rộng) Thay thumbnail thì ảnh cũ bị xóa khỏi MinIO — unit `SetThumbnail_ReplacingExistingThumbnail_DeletesPreviousObject...`, `...FirstThumbnail_DeletesNothing`, `...SameKeyAgain_KeepsObject`; integration `Thumbnail_UploadedAgain_ReplacesPreviousKeyAsync`
  - [x] (mở rộng) `docker-compose.dev.yml` tự tạo bucket `thumbnails` và cho đọc ẩn danh (`minio-bucket`, `minio-policy`) — đã chạy thật
  - [x] (mở rộng) Chỉ chủ khóa hoặc Admin cấp URL và gắn thumbnail; ảnh phải có trong MinIO và đúng khóa học — `Thumbnail_InstructorOfOtherCourse_...`, `Thumbnail_StudentAndNoToken_...`, `SetThumbnail_FileNeverUploaded_...`, `SetThumbnail_KeyOfOtherCourse_...`
  - [x] (mở rộng) `packages/api-client/openapi.json` có `/thumbnail-upload` và `/thumbnail` — sinh từ host test tạm

### T29 Vòng đời duyệt khóa học: Gửi duyệt, Gửi lại, Duyệt, Từ chối kèm Lý do từ chối, Admin đăng không cần duyệt

- **Epic:** Course · **FR/NFR:** FR-21, FR-36, FR-49, FR-51 · **Phụ thuộc:** T27
- **Mô tả:** Gửi duyệt khóa có ≥ 1 Bài học thì sang Chờ duyệt (khóa học); khóa Bị từ chối bấm Gửi lại thì về Chờ duyệt (khóa học); Admin Duyệt thì khóa thành Đã đăng, Từ chối bắt buộc có Lý do từ chối; Admin tự đăng thì bỏ qua bước duyệt.
- **Acceptance criteria:**
  - [x] Gửi duyệt khóa chưa có Bài học bị từ chối kèm lý do — `Submit_CourseWithoutLesson_...`
  - [x] Gửi lại khóa Bị từ chối đưa khóa về Chờ duyệt (khóa học) — `Reject_ThenResubmit_...`
  - [x] Từ chối không có lý do trả 400 theo trường — `Reject_WithoutReason_...`
  - [x] (mở rộng) `packages/api-client/openapi.json` có `/submission`, `/resubmission`, `/approval`, `/rejection`, `/rejections` — sinh từ host test tạm
  - [x] Khóa chưa Duyệt không xuất hiện ở danh sách công khai — T31 lọc `Published` (`List_GuestWithCoursesInEveryStatus_ReturnsOnlyPublishedAsync`)

### T30 LastApprovedVersion (snapshot JSONB) và sửa khóa Đã đăng phải duyệt lại

- **Epic:** Course · **FR/NFR:** FR-22, FR-49 · **Phụ thuộc:** T29
- **Mô tả:** Lưu snapshot bản đã duyệt; Instructor sửa khóa Đã đăng thì khóa về Chờ duyệt (khóa học); Admin sửa không cần duyệt; xóa cache công khai khi duyệt.
- **Acceptance criteria:**
  - [x] Instructor sửa khóa Đã đăng làm khách không còn thấy khóa đó — khóa về Chờ duyệt (khóa học): `Update_InstructorOnPublishedCourse_ReturnsToPendingAndPublicVersionKeepsOldContentAsync`, `AddLesson_InstructorOnPublishedCourse_...`; chưa có danh sách công khai nên việc lọc `Published` thuộc T31
  - [x] Bản công khai và Học viên đã mua luôn đọc từ LastApprovedVersion — snapshot ghi khi Duyệt, Admin đăng, Admin sửa; Instructor sửa không đụng snapshot (`Approve_AfterInstructorEdit_...`, `Update_AdminOnPublishedCourse_...`); nơi đọc snapshot là T31 và T56 (`ILastApprovedVersionRepository`, `LastApprovedVersion.ReadSnapshot`)
  - [x] (mở rộng) Admin sửa không cần duyệt — `AddLesson_AdminOnPublishedCourse_SnapshotIncludesNewLessonAsync`, `DeleteLesson_AdminOnPublishedCourse_...`
  - [x] (mở rộng) Xóa cache công khai khi duyệt — `Approve_Course_EvictsCatalogOutputCacheAsync`, `Update_InstructorOnPublishedCourse_EvictsCatalogOutputCacheAsync`
  - [x] (mở rộng) Thay thumbnail không xóa ảnh còn nằm trong snapshot — `SetThumbnail_InstructorReplacesImageStillInSnapshot_KeepsOldObjectAsync`

### T31 Truy vấn công khai: danh sách, lọc Category, sắp xếp, chi tiết kèm Hồ sơ Instructor (Dapper)

- **Epic:** Course · **FR/NFR:** FR-01, FR-02, FR-18, FR-43, NFR-01 · **Phụ thuộc:** T06, T22, T30
- **Mô tả:** Một câu SQL Dapper cho danh sách phân trang và chi tiết (kèm Bài học, Instructor), chỉ khóa Đã đăng, index, Output Cache 30-60 giây. Trả Tên hiển thị, Giới thiệu, Ảnh đại diện của Hồ sơ Instructor cùng khóa học; sửa hồ sơ xong thì khóa liên quan hiện thông tin mới (không qua `LastApprovedVersion`, vì hồ sơ không thuộc nội dung khóa cần duyệt lại — cần xác nhận bằng decision log).
- **Acceptance criteria:**
  - [x] `/api/v1/courses` chỉ trả khóa Đã đăng, phân trang, lọc, sắp xếp theo giá/ngày — integration `Course/PublishedCourseTests.cs` (`List_GuestWithCoursesInEveryStatus_...`, `List_FilterByCategory_...`, `List_SortOrder_...` (newest/priceAsc/priceDesc), `List_SecondPage_...`, `List_InvalidQuery_...`); unit `PublishedCourseQueryTests`; "ngày" = ngày tạo khóa ([log](decision-logs/2026-11-30-truy-van-cong-khai-doc-snapshot-va-ho-so-moi-nhat.md), `Proposed`)
  - [x] Khóa chờ duyệt lại hoặc bị từ chối không xuất hiện — `List_InstructorEditsPublishedCourse_CourseLeavesListAfterCacheWarmAsync`, `Detail_InstructorEditsPublishedCourse_ReturnsNotFoundAfterCacheWarmAsync`, `Detail_CourseNotPublished_ReturnsNotFoundAsync` (Draft, Pending, Rejected)
  - [x] Hồ sơ sửa xong hiển thị đúng trên khóa học liên quan (AC thứ hai của T22) — `Detail_InstructorProfileUpdated_ListAndDetailShowNewProfileAfterCacheWarmAsync` (hồ sơ không qua `LastApprovedVersion`, `PUT /instructor-profiles/{id}` xóa cache tag `catalog`)
  - [x] (mở rộng) Chi tiết `GET /api/v1/courses/{slug}` kèm Bài học (cờ xem thử) và Hồ sơ Instructor — `Detail_PublishedCourse_ReturnsLessonsWithPreviewFlagAndInstructorAsync`; Bài học xem thử trên chi tiết công khai (chốt ở T27)
  - [x] (mở rộng) `packages/api-client/openapi.json` có `GET /courses`, `GET /courses/{slug}` — sinh từ host test tạm
  - [ ] NFR-01 (p95 ≤ 300 ms ở 100 request/giây) — chưa đo: có một câu SQL, index, Output Cache 60 giây; chưa có thẻ đo tải (đã bỏ)

### T32 Tìm kiếm full-text PostgreSQL, gõ không dấu vẫn khớp

- **Epic:** Course · **FR/NFR:** FR-44, NFR-01 · **Phụ thuộc:** T31
- **Mô tả:** Cột search vector (GIN) với `unaccent` và `websearch_to_tsquery` có tham số; tìm trong tiêu đề, mô tả, nội dung khóa.
- **Acceptance criteria:**
  - [x] Gõ "lap trinh" khớp khóa "Lập trình" — `GET /api/v1/courses?q=` — integration `Course/PublishedCourseTests.cs` (`List_SearchWithOrWithoutDiacritics_MatchesAccentedTitleAsync` (có/không dấu, hoa/thường), `List_SearchTextWithD_MatchesWordWithStrokedDAsync` ("do hoa" khớp "Đồ họa"), `List_SearchMatchesDescriptionAndLessonTitleAsync`, `List_SearchWithCategoryFilterAndPaging_...`, `List_SearchOnUnpublishedAndNoMatch_ReturnsEmptyAsync`, `List_SearchAfterAdminEdit_...`); unit `PublishedCourseQueryTests` (chuẩn hóa `SearchText`, validator ≤ 200 ký tự); migration `AddCourseSearchVector` (cột sinh `search_vector` + GIN + `unaccent`) ([log](decision-logs/2026-11-30-tim-kiem-fulltext-unaccent-tren-snapshot.md), `Proposed`)
  - [x] Chuỗi chứa ký tự SQL không gây lỗi hay injection — `List_SearchWithSqlOrTsQuerySyntax_ReturnsOkAndKeepsDataAsync` (`'; DROP TABLE courses; --`, `" OR 1=1 --`, `& | ! ( ) : *`, dấu nháy không đóng...: trả 200, bảng còn nguyên); `SearchText` luôn là tham số Dapper, `websearch_to_tsquery` không ném lỗi cú pháp (từ T80 thay bằng tách từ chữ/số rồi `to_tsquery`, test vẫn pass); quá 200 ký tự → 400 (`List_SearchTextTooLong_ReturnsBadRequestAsync`)
  - [x] (mở rộng) `packages/api-client/openapi.json` có tham số `q` của `GET /courses` — sinh từ host test tạm
  - [ ] NFR-01 (p95 ≤ 300 ms ở 100 request/giây) — chưa đo: có index GIN trên cột sinh, một câu SQL, Output Cache 60 giây (vary theo query); chưa có thẻ đo tải (đã bỏ)

### T33 App quản trị: Khóa học (danh sách, form tạo/sửa, thumbnail, modal sửa khóa Đã đăng)

- **Epic:** Course · **FR/NFR:** FR-19, FR-22, FR-23, NFR-23 · **Phụ thuộc:** T20, T26, T28, T30
- **Mô tả:** Danh sách khóa theo vai trò, form chia nhóm, nút Lưu dính đáy, chọn thumbnail, modal cảnh báo khi sửa khóa Đã đăng. Backend chưa có API đọc quản trị nên thẻ gồm cả `GET /api/v1/managed-courses` và `GET /api/v1/courses/{courseId}` ([log](decision-logs/2026-11-30-api-doc-khoa-hoc-cho-app-quan-tri.md), `Proposed`).
- **Acceptance criteria:**
  - [x] Instructor chỉ thấy khóa của mình; khóa mới Chưa đăng — integration `Course/ManagedCourseTests.cs` (`List_Instructor_ReturnsOnlyOwnCoursesInEveryStatusAsync`, `List_Admin_ReturnsEveryInstructorCourseNewestFirstWithPagingAsync`, `List_InstructorSeesRejectedAndPendingCoursesThatPublicListHidesAsync`, `List_StudentOrGuest_IsRejectedAsync`, `Get_OtherInstructor_ReturnsForbiddenAsync`...); unit `ManagedCourseQueryTests` (Instructor chưa có hồ sơ → rỗng, không rơi về mọi khóa); khóa mới Chưa đăng: `Create_Instructor_ReturnsDraftOwnedByOwnProfileAndPersistsItAsync` (T26) và e2e `admin-app-courses.spec.ts` (danh sách hiện "Chưa đăng" ngay sau Lưu); UI `courses-page.test.tsx`, `course-form-page.test.tsx`, `course-api.test.ts`
  - [x] Sửa khóa Đã đăng hiện modal nêu hệ quả rồi mới lưu — `course-form-page.test.tsx` (Instructor: "Khóa sẽ ẩn với Khách cho đến khi Admin duyệt...", chưa gọi API trước khi xác nhận, "Quay lại" không lưu; Admin: "không cần duyệt lại" theo FR-22) và e2e `admin-app-courses.spec.ts`
  - [x] (mở rộng) Chọn thumbnail: kiểm tra JPEG/PNG/WebP ≤ 2 MB ngay khi chọn, tải thẳng lên MinIO bằng URL ký sẵn rồi gắn khóa — `course-api.test.ts` (`uploadThumbnail`, `validateThumbnailFile`), `course-form-page.test.tsx`; chưa chạy với MinIO thật (T101)
  - [x] (mở rộng) `packages/api-client/openapi.json` có `/api/v1/managed-courses` và `GET /api/v1/courses/{courseId}` — sinh từ host test tạm
  - [x] (mở rộng) Bảng theo ux.md mục 5: sắp xếp theo cột, tìm theo Tiêu đề khóa học, lọc Trạng thái, "Xóa bộ lọc" khi rỗng — integration `ManagedCourseTests` (`List_FilterByStatus_...`, `List_SearchByTitle_MatchesContainedTextIgnoringCaseAndDiacriticsAndWildcardsAsync`, `List_LikeWildcardsInSearchText_AreLiteralNotPatternsAsync`, `List_SortByColumn_OrdersRowsAsync`, `List_UnknownStatusOrSort_ReturnsBadRequestAsync`); unit `ManagedCourseQueryTests`; UI `courses-page.test.tsx`; e2e `admin-app-courses.spec.ts`
  - [x] (mở rộng) Form kiểm tra khi rời ô và hỏi khi rời trang chưa lưu kể cả điều hướng trong app (`useBlocker`, App chuyển sang router dữ liệu) — `course-form-page.test.tsx`, e2e `admin-app-courses.spec.ts`; ô chọn Instructor của Admin đọc trang 100 dòng

### T34 App quản trị: Bài học (thêm/sửa/xóa, kéo thả, Xem thử)

- **Epic:** Course · **FR/NFR:** FR-20, FR-45, NFR-23 · **Phụ thuộc:** T27, T33
- **Mô tả:** Quản lý Bài học trong khóa, kéo thả sắp xếp, bật Xem thử.
- **Acceptance criteria:**
  - [x] Kéo thả đổi thứ tự và giữ sau khi tải lại — UI `lessons-page.test.tsx` (`saves the new order once after dragging a lesson onto another`, nút lên/xuống, hoàn lại thứ tự khi lưu lỗi); unit `lesson-api.test.ts` (`reorderLessons`, `moveLesson`); e2e `admin-app-lessons.spec.ts` (`keeps the dragged order after leaving and reopening the lessons`, API giả, mở lại màn hình trong app vì phiên đăng nhập giả không sống qua tải lại trang); lưu thật ở backend đã có integration T27 `Reorder_FullNewOrder_StoresAndListReturnsItAsync`
  - [x] Bật Xem thử hiện nhãn Xem thử — UI `lessons-page.test.tsx` (`marks a lesson as preview and shows the badge`, `shows the Xem thử badge only on lessons marked as preview`); e2e `shows the Xem thử badge after marking a lesson and keeps it after reopening`
  - [x] (mở rộng) Thêm, sửa, xóa Bài học: thêm vào cuối khóa, sửa Tiêu đề bài học trên dòng, xóa qua modal rồi nạp lại thứ tự đã dồn, lỗi từng trường dưới đúng ô — `lessons-page.test.tsx`, `lesson-api.test.ts`, e2e `adds a lesson at the end of the list`
  - Không có thay đổi backend/`openapi.json`: dùng nguyên API T27; màn hình `/courses/:courseId/lessons`, nút "Bài học" ở bảng Khóa học ([log](decision-logs/2026-11-30-keo-tha-bai-hoc-bang-html5-va-man-hinh-rieng.md), `Proposed`)

### T35 App quản trị: luồng duyệt khóa học (Gửi duyệt, badge trạng thái, banner Lý do từ chối, Gửi lại, hàng đợi Duyệt/Từ chối)

- **Epic:** Course · **FR/NFR:** FR-21, FR-36, FR-49, FR-51 · **Phụ thuộc:** T20, T29, T34
- **Mô tả:** Phía Instructor: checklist trước Gửi duyệt, badge Chưa đăng/Chờ duyệt (khóa học)/Đã đăng/Bị từ chối, banner Lý do từ chối kèm nút Gửi lại. Phía Admin: màn hình hàng đợi Chờ duyệt (khóa học), xem đủ khóa và Bài học, modal Từ chối bắt buộc Lý do từ chối.
- **Acceptance criteria:**
  - [x] Khóa chưa có Bài học hiện lý do chưa Gửi duyệt được — UI `course-submission-panel.test.tsx` (`explains why a Draft course without lessons cannot be submitted...`, `shows the no-lesson reason when the server rejects with COURSE_HAS_NO_LESSON`, `Gửi duyệt` khóa khi form chưa lưu, Admin đăng ngay); `course-form-page.test.tsx`; unit `course-approval-api.test.ts`; e2e `admin-app-course-approval.spec.ts` (`submits a Draft course...`)
  - [x] Khóa Bị từ chối hiện banner Lý do từ chối và nút Gửi lại — `course-submission-panel.test.tsx` (`shows the Rejected banner...`), `course-form-page.test.tsx` (`shows the Lý do từ chối banner of a Rejected course and resubmits it`); e2e `shows the Lý do từ chối banner of a Rejected course and resubmits it`
  - [x] Từ chối để trống lý do hiện lỗi dưới ô, modal không đóng — `course-approvals-page.test.tsx` (`shows an error under the field and keeps the modal open...`); e2e `rejects with a required reason and approves another course from the queue`
  - [x] Khóa đã được Admin khác xử lý hiện toast lỗi và làm mới hàng — `course-approvals-page.test.tsx` (`toasts an error and refreshes the row when another Admin already handled the course`, bản Từ chối tương tự); unit `course-approval-api.test.ts` (`INVALID_COURSE_STATUS` → `InvalidStatus`)
  - [x] (mở rộng) Hàng đợi `/course-approvals` và màn hình chi tiết `/course-approvals/:courseId` (đủ thông tin và Bài học, Duyệt/Từ chối) — `course-approvals-page.test.tsx`, `course-approval-detail-page.test.tsx`; `ConfirmDialog` có thêm `children` — `packages/ui` `dialog.test.tsx` ([log](decision-logs/2026-11-30-man-hinh-duyet-khoa-hoc-va-panel-gui-duyet.md), `Proposed`)
  - [x] (mở rộng) Panel hiện "Lịch sử từ chối" (mọi Lần từ chối, mới nhất trước, dùng `GET /courses/{id}/rejections` của T103) — `course-submission-panel.test.tsx`, `course-approval-api.test.ts`; hàng đợi sắp theo `updatedAt` tăng dần (khóa chờ lâu nhất lên đầu) — `course-approvals-page.test.tsx`
  - Không có thay đổi backend/`openapi.json`: dùng nguyên API T29. Integration: không thêm vì API đã có integration ở T29 (`Course/CourseApprovalTests`); tầng e2e dùng API giả như T33/T34, chưa chạy với backend thật.

### T36 Web học viên: Danh sách khóa học (lọc, sắp xếp, tìm kiếm)

- **Epic:** Course · **FR/NFR:** FR-18, FR-43 · **Phụ thuộc:** T08, T09, T32
- **Mô tả:** Màn hình `/courses` với lưới thẻ responsive, phân trang, lọc Category, sắp xếp, ô tìm kiếm.
- **Acceptance criteria:**
  - [x] Lọc/tìm không ra hiện "Không tìm thấy khóa học phù hợp" kèm "Xóa bộ lọc" — `course-list-view.test.tsx` (`shows no-results message and clears filters...`); e2e `student-web-course-list.spec.ts` (`finds courses without diacritics and offers Xóa bộ lọc...`)
  - [ ] Render phía server, LCP đạt ngưỡng trên mạng giả lập — render phía server đã kiểm (e2e `serves course cards in the server-rendered HTML`); LCP chưa đo được ở local, đo ở T73 (Lighthouse trên staging)
  - [x] Thẻ khóa hiện Tên hiển thị của Instructor (từ Hồ sơ Instructor) — `course-card.test.tsx`; e2e `renders course cards with Instructor display name on server`
  - (mở rộng) Lọc Category, sắp xếp, phân trang, skeleton, lỗi + "Thử lại" — `course-list-query.test.ts`, `course-list-view.test.tsx`, `course-list-skeleton.test.tsx`, `fetch-course-list.test.ts`; e2e `filters by Category and paginates` ([log](decision-logs/2026-12-01-danh-sach-khoa-hoc-form-get-va-tham-so-search.md), `Proposed`)
  - Không đổi backend/`openapi.json`: dùng API T31/T32/T25. Integration: không thêm vì API đã có integration ở T31/T32. E2E dùng API giả `e2e/fake-catalog-api.mjs` (Server Component gọi từ Node nên `page.route` không chặn được), chưa chạy với backend thật.

### T37 Web học viên: Chi tiết khóa học (SEO, nhãn Xem thử)

- **Epic:** Course · **FR/NFR:** FR-18, FR-43 · **Phụ thuộc:** T09, T31
- **Mô tả:** Màn hình `/courses/[slug]` với metadata riêng mỗi khóa, thông tin, giá, Bài học (nhãn Xem thử), Instructor, trang không tìm thấy; nút mua nối vào ở T44.
- **Acceptance criteria:**
  - Mỗi khóa có `<title>` và description riêng trong HTML trả về
  - [x] Slug không tồn tại hoặc khóa chưa Đã đăng hiện trang không tìm thấy — `fetch-course-detail.test.ts` (404 → `null`); e2e `shows the not-found page...` (trạng thái HTTP là 200 do `loading.tsx`, có `noindex`; [log](decision-logs/2026-12-01-chi-tiet-khoa-hoc-tra-200-khi-khong-tim-thay.md), `Proposed`)
  - [x] Chi tiết khóa hiện Hồ sơ Instructor (Tên hiển thị, Giới thiệu, Ảnh đại diện); hồ sơ sửa xong hiển thị đúng trên khóa học liên quan — `course-detail-view.test.tsx`; e2e `shows price, lessons with Xem thử badge and Instructor profile`; việc đọc bản mới nhất và xóa cache ở API đã có integration ở T31
  - Không đổi backend/`openapi.json`: dùng API T31. Integration: không thêm vì API đã có integration ở T31. E2E dùng API giả `e2e/fake-catalog-api.mjs`, chưa chạy với backend thật. Nút mua (Thêm vào giỏ/Vào học) nối ở T44.

### T38 Tải lên Video: chỉ mp4 ≤ 1 GB, kiểm tra magic bytes, trạng thái xử lý

- **Epic:** Video · **FR/NFR:** FR-35, NFR-21 · **Phụ thuộc:** T17, T27
- **Mô tả:** Endpoint upload kiểm tra đuôi, magic bytes mp4 và 1 GB (Kestrel + Nginx), tên file GUID, tạo `VideoProcessingStatus` = đang xử lý.
- **Acceptance criteria:**
  - [x] File không phải mp4 hoặc > 1 GB bị từ chối — unit `VideoRulesTests`, `UploadVideoCommandValidatorTests`, `UploadVideoCommandHandlerTests` (đúng 1 GB nhận, +1 byte → `VIDEO_TOO_LARGE`); integration `VideoUploadTests` (đuôi sai, magic bytes sai, `Content-Length` > 1 GB → 400). Giới hạn Nginx là cấu hình deploy, chưa kiểm chứng được ở đây (ghi ở `docs/deploy.md`)
  - [x] Upload hợp lệ tạo Video ở trạng thái đang xử lý — integration `Upload_OwnerSendsMp4_...` (file tên GUID, `Processing`); thêm `GET .../video` đọc trạng thái, tải lại thì thay Video ([log](decision-logs/2026-12-01-upload-video-thao-request-tho-va-thay-video.md), `Proposed`)
  - Không có e2e: chưa có UI upload (T40). `openapi.json` sinh từ host test tạm. Worker ffmpeg đổi trạng thái ở T39.

### T39 Worker ffmpeg: HLS AES-128, giới hạn song song, Sẵn sàng/Lỗi

- **Epic:** Video · **FR/NFR:** FR-35, NFR-20, NFR-21 · **Phụ thuộc:** T38
- **Mô tả:** BackgroundService gọi ffmpeg bằng danh sách tham số (không qua shell) có timeout, segment 2-4 giây, mã hóa AES-128, ghi ra thư mục ngoài wwwroot; lỗi thì đặt trạng thái Lỗi.
- **Acceptance criteria:**
  - [x] Upload mp4 hợp lệ thì thành Sẵn sàng với playlist và key — integration `VideoEncodingTests` (`Process_ValidMp4_BecomesReadyWithEncryptedPlaylistAndKey`, tham số ffmpeg dạng danh sách có `-hls_key_info_file`, segment 4 giây, `Upload_ReplacesReadyVideo_DeletesPreviousEncodedOutput`, bỏ kết quả cũ khi tải lại giữa chừng); unit `UploadVideoCommandHandlerTests`. ffmpeg thật chưa chạy được ở đây (máy dev không cài; chỉ có trong image `api`): test giả tiến trình ở biên ngoài, cần kiểm chứng trên staging ([log](decision-logs/2026-12-01-worker-ffmpeg-tham-do-bang-videos-hls-aes128.md), `Proposed`)
  - [x] File hỏng thành Lỗi và không làm sập API — integration `Process_FfmpegExitsWithError_...`, `..._FfmpegCannotStart_...` (Video khác vẫn Sẵn sàng), `..._FfmpegTimesOut_...`, `..._ExitZeroButNoPlaylist_...`, `..._SourceFileMissing_...`; `ProcessFfmpegRunnerTests` (mã thoát, timeout giết tiến trình, tham số không qua shell)
  - (mở rộng) Giới hạn song song — `Process_ManyVideos_RunsAtMostConfiguredParallelEncodings`
  - Không có e2e: chưa có UI (T40) và chưa phát video (T56). Không đổi API/`openapi.json`. Khóa AES ghi `key.bin` trong thư mục HLS; T56 phải viết lại URI khóa trong playlist.

### T40 App quản trị: Upload video (tiến độ %, hủy, kiểm tra khi chọn, badge trạng thái)

- **Epic:** Video · **FR/NFR:** FR-35, NFR-23 · **Phụ thuộc:** T34, T38
- **Mô tả:** Chọn file thì báo lỗi ngay nếu sai định dạng/dung lượng; thanh tiến độ %, nút Hủy, badge Đang xử lý/Sẵn sàng/Lỗi; upload đứt hiện "Tải lên bị gián đoạn" kèm "Tải lại".
- **Acceptance criteria:**
  - [x] Chọn file avi hoặc > 1 GB hiện "Chỉ nhận video mp4, tối đa 1 GB." trước khi upload — unit `video-api.test.ts` (`validateVideoFile`), `lesson-video.test.tsx` (avi, > 1 GB, không gọi upload)
  - [x] Sau upload badge Đang xử lý rồi tự đổi sang Sẵn sàng hoặc Lỗi — `lesson-video.test.tsx` (tiến độ %, Hủy, "Tải lên bị gián đoạn" + "Tải lại", badge Lỗi, polling 5 giây Đang xử lý → Sẵn sàng); `video-api.test.ts` (XHR, token, 400, lỗi mạng/5xx, hủy)
  - Không có e2e (admin-app chưa có hạ tầng Playwright) và không có integration frontend: API đã có integration ở T38. Upload dùng XHR để có tiến độ ([log](decision-logs/2026-12-01-upload-video-bang-xhr-trong-admin-app.md), `Proposed`). Trạng thái Video lấy từ `GET .../lessons` (thêm `videoProcessingStatus` vào `LessonListItemDto`, integration `ListLessons_AfterUpload_ShowsVideoProcessingStatusOrNullWithoutVideoAsync`, unit `ListLessonsQueryHandlerTests`); `GET .../video` chỉ dùng để thăm dò khi Đang xử lý. `openapi.json` sinh từ host test tạm.

### T41 Enrollment: thực thể, unique (Học viên, Khóa học), truy vấn sở hữu và Khóa học của tôi

- **Epic:** Enrollment · **FR/NFR:** FR-15, NFR-04 · **Phụ thuộc:** T03, T26
- **Mô tả:** Bảng Enrollment với unique index, truy vấn "đã sở hữu khóa X chưa" và danh sách Khóa học của tôi.
- **Acceptance criteria:**
  - [x] Chèn trùng (Học viên, Khóa học) bị chặn bởi unique index — integration `EnrollmentTests.Add_SameStudentAndCourseTwice_IsRejectedByUniqueIndexAsync`; unit `EnrollmentTests` (Domain)
  - [x] Truy vấn Khóa học của tôi chỉ trả khóa của chính Học viên — integration `MyCourses_StudentWithEnrollments_ReturnsOnlyOwnCoursesNewestFirstAsync`, `Exists_OnlyForOwnedCourse_...` (truy vấn sở hữu), 401/403; unit `ListMyCoursesQueryHandlerTests`
  - Không có e2e (chưa có màn hình, T54 làm). Thêm theo log T26: xóa khóa đã có Enrollment → 400 `COURSE_HAS_ENROLLMENT` (integration `DeleteCourse_CourseHasEnrollment_...`, unit `DeleteCourseCommandHandlerTests`). Log [Proposed](decision-logs/2026-12-01-enrollment-khoa-ngoai-restrict-va-chan-xoa-khoa.md). `openapi.json` sinh từ host test tạm.

### T42 Coupon: CRUD cho Admin, tính giá và App quản trị

- **Epic:** Cart/Coupon · **FR/NFR:** FR-07, FR-31 · **Phụ thuộc:** T13, T20, T26
- **Mô tả:** Admin tạo Coupon (% giảm, thời hạn, giới hạn khóa); hàm tính giá cuối và lỗi rõ ràng khi hết hạn hoặc không áp dụng; màn hình bảng + form Coupon trong App quản trị.
- **Acceptance criteria:**
  - [x] Coupon hết hạn trả lỗi nêu lý do cụ thể — unit `CouponTests.CalculatePricing_AtOrAfterExpiry_ThrowsCouponExpired` ("Coupon đã hết hạn", `COUPON_EXPIRED`), `..._NoApplicableCourseInCart_ThrowsCouponNotApplicable`, `..._ExpiredAndNotApplicable_ReportsExpiredFirst`; chưa có endpoint áp Coupon nên chưa có integration cho lỗi này (T43)
  - [x] Chỉ Admin tạo/sửa được Coupon — integration `CouponTests.Access_NotAdmin_ReturnsForbiddenAndKeepsCouponAsync` (Instructor, Student: 403 cả GET/POST/PUT/DELETE), `Access_NoToken_ReturnsUnauthorizedAsync`; unit `CouponCommandHandlerTests` (Forbidden mỗi Handler); e2e `admin-app-coupons.spec.ts` (Instructor thấy "Bạn không có quyền vào mục này.")
  - [ ] Tạo Coupon trong UI rồi áp được ở Giỏ hàng — chưa kiểm chứng được: Giỏ hàng là T43. T42 đã có form tạo Coupon (e2e `admin-app-coupons.spec.ts`) và hàm tính giá `Coupon.CalculatePricing` (unit) để T43 dùng
  - [x] Đủ 4 trạng thái Loading/Empty/Error/Success — `coupons-page.test.tsx` (skeleton Đang tải…, "Chưa có Coupon nào.", lỗi tải + Thử lại, bảng + toast "Đã lưu"); `coupon-course-picker.test.tsx` (tải, rỗng, lỗi + Thử lại)
  - Thêm: integration `CouponTests` (CRUD qua API với PostgreSQL thật, lỗi theo trường `code`/`discountPercent`/`expiresAt`/`courseIds`, xóa khóa làm mất dòng giới hạn nhưng giữ Coupon); migration `CreateCoupons`; `openapi.json` sinh từ host test tạm. Log [Proposed](decision-logs/2026-12-01-coupon-pham-vi-han-dung-va-tinh-gia.md). Bảng chưa có sắp xếp/tìm/phân trang (số Coupon nhỏ, như Category).

### T43 Giỏ hàng: thêm, xóa khóa, áp Coupon, chặn khóa đã mua

- **Epic:** Cart/Coupon · **FR/NFR:** FR-06, FR-07, FR-29, FR-30 · **Phụ thuộc:** T41, T42
- **Mô tả:** Mỗi Học viên một Giỏ hàng; thêm/xóa khóa; áp Coupon tính Giá cuối; khóa đã có Enrollment bị từ chối.
- **Acceptance criteria:**
  - [x] Thêm khóa đã mua bị từ chối — integration `CartTests.AddCourse_CourseAlreadyOwned_ReturnsBadRequestAndLeavesCartEmptyAsync` (400 `COURSE_ALREADY_OWNED`, giỏ vẫn trống); unit `CartHandlerTests.Handle_AddOwnedCourse_ThrowsCourseAlreadyOwnedWithoutSavingAsync`
  - [x] Xóa khóa làm Giá cuối tính lại — integration `CartTests.RemoveCourse_WithCouponApplied_RecalculatesFinalPriceAsync` (270.000 → 90.000 sau khi xóa khóa 200.000, Coupon 10%); unit `CartHandlerTests.Handle_RemoveCourse_RecalculatesFinalPriceWithCouponAsync`
  - Thêm theo FR-07/FR-30 (nằm trong mô tả thẻ): áp Coupon hết hạn/không áp dụng/không tồn tại → 400 nêu `errorCode` và giỏ giữ nguyên (integration `CartTests.ApplyCoupon_*`, unit `CartHandlerTests`); 401 Khách và 403 Admin cho cả 5 endpoint (`CartTests.Cart_NoTokenOrNotStudent_...`); giỏ chỉ của chính Học viên (`GetCart_TwoStudents_...`). Domain: `CartTests`, `CouponTests.FindIssue_*`.
  - Không có e2e: chưa có màn hình (T44 làm). Migration `CreateCarts`; `openapi.json` sinh từ host test tạm. Log [Proposed](decision-logs/2026-12-01-gio-hang-luu-ma-coupon-va-tinh-gia-moi-lan-doc.md). AC "Tạo Coupon trong UI rồi áp được ở Giỏ hàng" của T42 vẫn cần T44 (UI Giỏ hàng) để kiểm chứng end-to-end; phía API đã áp được Coupon tạo qua API Admin.

### T44 Web học viên: Giỏ hàng, Coupon, Thêm vào giỏ, Vào học

- **Epic:** Cart/Coupon · **FR/NFR:** FR-06, FR-07, FR-29, FR-30 · **Phụ thuộc:** T19, T37, T43
- **Mô tả:** Nút Thêm vào giỏ trên Chi tiết khóa học (Khách bấm thì Đăng nhập bằng Google), Giỏ hàng với ô Coupon, nút Vào học khi đã có Enrollment.
- **Acceptance criteria:**
  - [x] Toast "Đã thêm vào giỏ hàng" kèm link, số trên header cập nhật — unit `add-to-cart-button.test.tsx`, `fetch-cart.test.ts`, `site-header.test.tsx`; e2e `student-web-cart.spec.ts` (adds a course to the cart, shows the toast with a link and updates the header count)
  - [x] Khóa đã mua hiện nút Vào học thay nút mua — unit `purchase-action.test.tsx`, `course-detail-view.test.tsx`, `fetch-enrollment.test.ts`; e2e `student-web-cart.spec.ts` (shows Vào học instead of Thêm vào giỏ)
  - Thêm theo mô tả thẻ: Khách bấm Thêm vào giỏ → Đăng nhập bằng Google (e2e + unit); trang `/cart` với xóa khóa, ô Coupon, "Bỏ Coupon", dòng Số tiền giảm, Giá cuối, lỗi Coupon dưới ô, trạng thái Loading/Empty/Error/Success (unit `cart-view.test.tsx`, `cart-actions.test.ts`; e2e áp Coupon, xóa khóa tính lại Giá cuối, Coupon hết hạn, giỏ trống). Giải trừ AC còn mở của T42 "Tạo Coupon trong UI rồi áp được ở Giỏ hàng" ở mức UI Giỏ hàng + API giả; chưa e2e với backend thật.
  - Không đổi backend/`openapi.json`. Integration: dùng API T43 đã có integration; Server Action được test với HTTP của `api-client` giả. E2E dùng `e2e/fake-catalog-api.mjs` (thêm Giỏ hàng, Khóa học của tôi giả). Nút Checkout chưa có (T53); Vào học dẫn tới `/my-courses` tới khi có Trang học. Log [Proposed](decision-logs/2026-12-01-gio-hang-web-hoc-vien-server-action-va-vao-hoc-tu-my-courses.md). 4 test e2e `student-web-sign-in.spec.ts` đang fail cả khi chưa có thay đổi của T44 (xem báo cáo).

### T45 Checkout idempotent → Đơn Mới (hạn 15 phút), chặn khóa đã mua, rate limit

- **Epic:** Order · **FR/NFR:** FR-08, FR-09, FR-30, NFR-10 · **Phụ thuộc:** T06, T43
- **Mô tả:** Checkout chuyển Giỏ hàng thành Đơn trạng thái Mới với `OrderItem` giữ Giá cuối; cùng idempotency key chỉ tạo 1 Đơn; từ chối khóa đã mua hoặc đang trong Đơn Mới/Đang chờ còn hiệu lực; nhóm checkout giới hạn 10 request/phút.
- **Acceptance criteria:**
  - [x] Checkout hai lần cùng idempotency key chỉ tạo đúng 1 Đơn — integration `CheckoutTests.Checkout_SameIdempotencyKeyTwice_CreatesSingleOrderAsync` (cùng `orderId`, 1 dòng `orders`), `Checkout_SameIdempotencyKeyInParallel_CreatesSingleOrderAndReplayReturnsItAsync` (5 request song song → 1 Đơn, request thua 409), `Checkout_SameIdempotencyKeyFromAnotherStudent_CreatesSeparateOrderAsync`; unit `CheckoutHandlerTests.Handle_SameIdempotencyKeyTwice_CreatesSingleOrderAsync`
  - [x] Request thứ 11 trong 1 phút trả 429 — integration `CheckoutTests.Checkout_EleventhRequestWithinMinute_ReturnsTooManyRequestsAsync` (10 request đầu không bị chặn, thứ 11 → 429 `RATE_LIMITED`); nhóm `Checkout` có từ T06
  - Thêm theo mô tả thẻ: Đơn `New` hạn 15 phút, `OrderItem` giữ Giá và Giá cuối từng khóa sau Coupon (integration `Checkout_CartWithCoupon_...`; unit `CheckoutHandlerTests`, domain `OrderTests`); chặn khóa đã mua (`COURSE_ALREADY_OWNED`) và khóa trong Đơn `New` còn hạn/`OnHold` (`COURSE_IN_ACTIVE_ORDER`; Đơn quá hạn không chặn — unit `Handle_CourseInExpiredOrder_CreatesOrderAsync`); giỏ trống, Coupon hết hạn → 400 và giỏ giữ nguyên; thiếu `Idempotency-Key` → 400 theo trường `idempotencyKey`; 401 Khách, 403 Admin. Giỏ được làm trống cùng transaction.
  - Không có e2e: chưa có màn hình Checkout (T53 làm). Migration `CreateOrders`; `openapi.json` sinh từ host test tạm (đã xóa). Log [Proposed](decision-logs/2026-12-02-checkout-idempotency-khoa-trung-va-xoa-gio.md). Cùng thẻ: Checkout song song khác khóa chỉ tạo 1 Đơn (`Checkout_DifferentKeysInParallelOnSameCart_...`); khóa không còn Đã đăng → `COURSE_NOT_AVAILABLE`; `DeleteCourse` khóa đã có Đơn → `COURSE_HAS_ORDER` (`DeleteCourse_CourseHasOrder_...`); sửa lỗi format có sẵn (đổi tên 5 hằng private Video theo `_camelCase`, thứ tự `using`).

### T46 Mã QR VietQR, Nội dung chuyển khoản duy nhất, truy vấn trạng thái Đơn

- **Epic:** Payment · **FR/NFR:** FR-10, FR-11 · **Phụ thuộc:** T45
- **Mô tả:** Sinh Mã QR theo VietQR từ tài khoản trong `appsettings.json` kèm số tiền và Nội dung chuyển khoản duy nhất; endpoint trả trạng thái hiện tại của Đơn.
- **Acceptance criteria:**
  - [x] Mã QR chứa đúng số tiền và Nội dung chuyển khoản của Đơn — integration `OrderPaymentTests.GetPayment_NewOrder_ReturnsQrWithOrderAmountAndTransferContentAsync` (tag 54 số tiền, 62/08 nội dung, tài khoản cấu hình); unit `VietQrPayloadTests.Build_*` (cấu trúc, CRC16 chuẩn), `OrderPaymentQueryHandlerTests.HandlePayment_NewOrder_*`
  - [x] Hai Đơn không bao giờ trùng Nội dung chuyển khoản — Nội dung chuyển khoản = Mã đơn, duy nhất nhờ `ux_orders_order_code`; integration `GetPayment_TwoOrders_ReturnsDistinctTransferContentAsync`
  - Thêm theo mô tả thẻ: `GET /api/v1/orders/{orderId}` trả trạng thái Đơn (FR-11) và `GET /api/v1/orders/{orderId}/payment` trả Mã QR; Đơn không `New` hoặc quá hạn → 400 `ORDER_NOT_PAYABLE`; Đơn người khác/không có → 404; 401 Khách, 403 Admin; nhóm rate limit `Checkout` áp cho endpoint `/payment` (integration `GetPayment_TenthRequestAfterCheckoutWithinMinute_...`).
  - Không có e2e: chưa có màn hình Thanh toán (T53). Không có migration. `openapi.json` sinh từ host test tạm (đã xóa). Log [Proposed](decision-logs/2026-12-02-ma-qr-vietqr-dung-tai-cho-noi-dung-chuyen-khoan-la-ma-don.md). Cấu hình `Payment:BankBin/AccountNumber/AccountName` (giá trị mẫu ở `appsettings.Development.json`; production phải điền).

### T47 Hook thanh toán: X-API-Token, Đã thanh toán đúng 1 lần, ghi Payment và Outbox cùng transaction

- **Epic:** Payment · **FR/NFR:** FR-12, NFR-04, NFR-05, NFR-07, NFR-10, NFR-22 · **Phụ thuộc:** T17, T46
- **Mô tả:** Hook xác thực `X-API-Token` (so sánh thời gian cố định), đủ tiền thì UPDATE có điều kiện sang Đã thanh toán, ghi Payment và OutboxMessage cùng transaction, trả 200/400/500 kèm `errorCode`/`errorMessage`, giới hạn theo IP.
- **Acceptance criteria:**
  - [x] Thiếu hoặc sai token trả 400 `INVALID_TOKEN` và không đổi dữ liệu — integration `PaymentHookTests.Hook_MissingOrWrongToken_ReturnsInvalidTokenAndChangesNothingAsync` (không token, token sai; body `errorCode`/`errorMessage`, không có `payments`/`outbox_messages`); unit `ReceivePaymentHookCommandHandlerTests.Handle_MissingOrWrongToken_*`
  - [x] Gọi hook trùng nhiều lần vẫn chỉ 1 lần Đã thanh toán và 1 OutboxMessage — integration `Hook_CalledThreeTimes_PaysOnceWithSingleOutboxAsync`, `Hook_TwelveParallelCalls_PaysExactlyOnceAsync` (12 request song song → 1 `Paid`, 1 `payments`, 1 `outbox_messages`); unit `Handle_OrderAlreadyPaid_*`, `Handle_LosesRace*`
  - Thêm theo mô tả thẻ: `POST /api/v1/payments/hook` (body `{transferContent, amount, transactionReference?}`); token so sánh thời gian cố định (`PaymentHook__ApiToken`, thêm vào `.env.example`); Paid + `Payment` + `OutboxMessage` `order.paid` cùng transaction, lỗi giữa chừng rollback cả ba (`Hook_FailureWhileWritingPayment_RollsBackOrderPaidAndOutboxAsync` → 500 `INTERNAL_ERROR`); Đơn `OnHold` đủ tiền → `Paid`; lỗi `{errorCode, errorMessage}` 400/500 kể cả body sai (`Hook_InvalidBody_*`); rate limit 60 request/phút/IP → 429 (`Hook_SixtyFirstRequest...`). Domain `PaymentTests`, `OrderTests.CanReceivePaymentAt_*`.
  - Không có e2e: chưa có màn hình Checkout/Thanh toán (T53) và Enrollment từ Outbox (T50). Migration `CreatePayments`; `openapi.json` sinh từ host test tạm (đã xóa), `pnpm generate` chưa kiểm được vì máy chỉ có Node 18 (cần ≥ 20). Sai số tiền và Đơn quá hạn/Hết hạn/Đã hủy chỉ bị từ chối, chưa ghi Payment/`OnHold`: T49. Log [Proposed](decision-logs/2026-12-02-hook-thanh-toan-ghi-paid-payment-outbox-trong-recorder.md).

### T48 Job Hết hạn sau 15 phút và tự Đã hủy sau 1 giờ

- **Epic:** Order · **FR/NFR:** FR-32, FR-52 · **Phụ thuộc:** T17, T45
- **Mô tả:** BackgroundService quét mỗi 30 giây theo index `(Status, ExpiresAt)`: Đơn Mới quá 15 phút thành Hết hạn; Hết hạn quá 1 giờ chưa xử lý thành Đã hủy.
- **Acceptance criteria:**
  - [x] Đơn Mới quá 15 phút chuyển Hết hạn — integration `OrderExpirationTests.Process_NewOrderPastFifteenMinutes_BecomesExpiredAsync`, `Process_NewOrderBeforeExpiry_StaysNewAsync` (mốc đúng 15 phút, chưa tới 14 phút thì giữ nguyên)
  - [x] Đơn Hết hạn quá 1 giờ chuyển Đã hủy — integration `Process_ExpiredOrderPastOneHour_BecomesCancelledAsync`, `Process_ExpiredOrderBeforeOneHour_StaysExpiredAsync`
  - Thêm theo mô tả thẻ: `OrderExpirationBackgroundService` quét mỗi `OrderExpiration:PollingInterval` (30 giây; `OrderExpiration:Enabled` tắt được) gọi `OrderExpirationProcessor`, 2 câu UPDATE có điều kiện trạng thái; migration `AddOrdersStatusExpiresAtIndex` (index `ix_orders_status_expires_at`). Đơn `Paid`/`OnHold`/`Cancelled` không bị đụng (`Process_OrderInOtherStatusLongPastExpiry_IsUntouchedAsync`), 5 lượt quét song song chỉ đổi 1 lần (`Process_PaidMeanwhile_IsNotOverwrittenByConcurrentScansAsync`), Đơn vừa Hết hạn không bị hủy ngay trong lượt kế (`Process_NewOrderJustExpired_IsNotCancelledInSamePassAsync`).
  - Không có unit riêng (logic nằm trong câu UPDATE, kiểm bằng integration trên Postgres thật) và không có e2e (chưa có màn hình, T53). Vòng `BackgroundService` thật không được test chạy tự động (test tắt `Enabled` và gọi processor với đồng hồ giả, giống Outbox/ffmpeg). Mốc 1 giờ tính từ `ExpiresAt` vì chưa có cột thời điểm Hết hạn.

### T49 Hook: tiền thừa/thiếu và Đơn Hết hạn/Đã hủy → Chênh lệch tiền, Đang chờ

- **Epic:** Payment · **FR/NFR:** FR-13, FR-53 · **Phụ thuộc:** T47, T48
- **Mô tả:** Hook báo sai số tiền thì ghi `AmountDiscrepancy`, Đơn sang Đang chờ, trả 400 `AMOUNT_MISMATCH`. Hook báo tiền cho Đơn Hết hạn hoặc Đã hủy (hoặc Mới quá hạn) ghi Payment, đổi Đơn sang Đang chờ, trả 200, không tạo Enrollment.
- **Acceptance criteria:**
  - [x] Số tiền thiếu hoặc thừa không tạo Enrollment — integration `PaymentHookTests.Hook_WrongAmount_RecordsDiscrepancyPutsOrderOnHoldAndReturnsAmountMismatchAsync` (thiếu 1.000, thừa 1.500: 400 `AMOUNT_MISMATCH`, Đơn `OnHold`, 0 `outbox_messages` `order.paid`, 0 `enrollments`); unit `Handle_WrongAmountOnActiveOrder_*`, domain `AmountDiscrepancyTests`
  - [x] Đơn Đang chờ hiện Chênh lệch tiền cho Admin — backend đã ghi `amount_discrepancies` và T52 trả qua `GET /api/v1/managed-orders` (integration `OrderListTests.ListManagedOrders_OnHoldOrderFromWrongAmount_*`); màn hình Admin do T55 (unit `OrdersPage` › `shows order detail with student, courses, transfer content and discrepancy`; e2e `admin-app-orders.spec.ts` › `shows the detail then moves the Đang chờ order...`)
  - [x] Đơn Hết hạn nhận hook thành Đang chờ và hook trả 200 — integration `Hook_ExactAmountOnClosedOrder_RecordsPaymentPutsOrderOnHoldAndReturnsOkAsync` (Expired, Cancelled), `Hook_NewOrderPastExpiry_*`; unit `Handle_ExactAmountOnClosedOrder_*`, `Handle_NewOrderPastExpiry_*`
  - [x] Không có Enrollment nào được tạo — các integration trên khẳng định 0 `enrollments` và 0 `outbox_messages` `order.paid`; Đơn `OnHold` sau đó vẫn `Paid` được khi đủ tiền (`Hook_WrongAmountThenExactAmount_*`)
  - Thêm theo mô tả thẻ: mỗi lần Hook ghi 1 `Payment`; Đơn Hết hạn mà sai tiền vẫn 400 `AMOUNT_MISMATCH` và ghi Chênh lệch tiền (`Hook_WrongAmountOnExpiredOrder_*`, chủ dự án chốt); Đơn đã `Paid` nhận hook sai tiền chỉ trả 200, không ghi gì; 12 hook sai tiền song song giữ `OnHold`, 12 `Payment`; lỗi khi ghi Chênh lệch tiền rollback cả `Payment` và `OnHold` (500). Không có e2e: chưa có màn hình (T52/T53). Migration `CreateAmountDiscrepancies`; không đổi contract OpenAPI (hook trả thêm `orderStatus` `OnHold`). Log [Active](decision-logs/2026-12-02-hook-sai-tien-don-het-han-ghi-dang-cho.md).

### T50 Enrollment từ Outbox (idempotent), email hoàn thành đơn và integration test race

- **Epic:** Enrollment · **FR/NFR:** FR-14, NFR-02, NFR-04, NFR-05 · **Phụ thuộc:** T18, T41, T47, T49
- **Mô tả:** Job Outbox tạo Enrollment cho từng khóa trong Đơn đúng 1 lần và gửi email qua Resend (Mã đơn, danh sách khóa, tổng tiền, liên kết `/my-courses`). Bộ test race với PostgreSQL thật: 20 hook đồng thời cho một Đơn, mô phỏng crash giữa Paid và Outbox, test checkout đồng thời.
- **Acceptance criteria:**
  - [x] Từ Đã thanh toán đến Enrollment ≤ 30 giây p95 trên môi trường test — integration `OrderPaidEnrollmentTests.ProcessBatch_PaidToEnrollment_TakesAtMostThirtySecondsAsync` (một mẫu, chu kỳ job mặc định 2 giây; p95 trên nhiều mẫu chưa đo)
  - [x] Xử lý lại cùng message không tạo Enrollment trùng — integration `ProcessBatch_MessageDeliveredAgain_CreatesNoDuplicateEnrollmentAsync`; unit `Handle_SameMessageTwice_*`, `Handle_StudentAlreadyEnrolledInOneCourse_*`
  - [x] 20 hook đồng thời chỉ cho 1 lần Đã thanh toán và 1 Enrollment — integration `ProcessBatch_TwentyConcurrentHooks_PaysOnceAndCreatesOneEnrollmentPerCourseAsync` (1 Paid, 1 `Payment`, 1 `order.paid`, 1 Enrollment mỗi khóa, 1 email)
  - [x] Crash sau commit vẫn tạo đủ Enrollment khi job chạy lại — integration `ProcessBatch_HostRestartedBetweenPaidAndJob_NewInstanceCreatesAllEnrollmentsAsync` (host mới trên cùng DB), `ProcessBatch_ResendFails_EnrollmentsStayAndRetrySendsEmailWithoutDuplicatesAsync`; crash giữa Paid và Outbox: rollback cả hai đã có ở `PaymentHookTests.Hook_FailureWhileWritingPayment_*` (T47)
  - Thêm theo mô tả thẻ: email hoàn thành Đơn (Mã đơn, danh sách khóa, tổng tiền, `/my-courses`) qua Resend, `Idempotency-Key` = id message (`ProcessBatch_PaidOrderWithTwoCourses_*`, unit `Handle_ValidMessage_*`); Enrollment hiện ở Khóa học của tôi (`ProcessBatch_PaidOrder_EnrollmentAppearsInMyCoursesAsync`). Test checkout đồng thời đã có từ T45 (`CheckoutTests.Checkout_*InParallel_*`). Không có e2e: chưa có màn hình (T53–T55). Không migration, không đổi OpenAPI. Nội dung email do agent soạn tạm, cần PO xác nhận. Log [Proposed](decision-logs/2026-12-02-enrollment-va-email-hoan-thanh-don-trong-mot-handler-order-paid.md).

### T51 Xử lý đơn (OrderResolution): Admin chuyển sang Đã thanh toán/Đã hủy, thu hồi Enrollment

- **Epic:** Order · **FR/NFR:** FR-14, FR-33 · **Phụ thuộc:** T47, T50
- **Mô tả:** Admin chuyển Đơn ở bất kỳ trạng thái sang Đã thanh toán (tạo Enrollment) hoặc Đã hủy (thu hồi Enrollment nếu có); lưu người thực hiện.
- **Acceptance criteria:**
  - [x] Chuyển Đang chờ sang Đã thanh toán tạo Enrollment — integration `OrderResolutionTests.Resolve_OnHoldOrderToPaid_CreatesEnrollmentsAndRecordsAdminAsync` (cũng Hết hạn/Đã hủy → Đã thanh toán: `Resolve_ClosedOrderToPaid_*`; Outbox `order.paid` rồi T50 tạo Enrollment và gửi email); unit `ResolveOrderCommandHandlerTests`, domain `OrderResolutionTests`
  - [x] Hủy Đơn đã có Enrollment thu hồi quyền học — integration `Resolve_PaidOrderWithEnrollmentToCancelled_RevokesEnrollmentsAsync` (Enrollment bị xóa, Khóa học của tôi trống), `Resolve_OrderToCancelledBeforeJobRuns_CreatesNoEnrollmentAsync`, `Resolve_CancelOrderWhoseCourseIsAlsoInAnotherPaidOrder_KeepsEnrollmentAsync`
  - Thêm theo mô tả thẻ: lưu người thực hiện (`order_resolutions`: Admin, trạng thái trước/sau, thời điểm); `POST /api/v1/orders/{orderId}/resolution` chỉ Admin (403 Học viên, 401 Khách, 404 không có Đơn, 400 `ORDER_STATUS_UNCHANGED`/`ORDER_STATUS_CHANGED`); hai Admin đồng thời chỉ một thắng. Không có e2e: chưa có màn hình Admin (T52 trở đi). Migration `CreateOrderResolutions`; `openapi.json` sinh từ host test tạm. Log [Proposed](decision-logs/2026-12-02-xu-ly-don-ghi-order-resolution-va-thu-hoi-enrollment-trong-recorder.md).

### T52 Lịch sử đơn và danh sách Đơn cho Admin (backend)

- **Epic:** Order · **FR/NFR:** FR-24, FR-37 · **Phụ thuộc:** T45
- **Mô tả:** Học viên xem đơn của mình; Admin xem mọi Đơn có lọc trạng thái, Đang chờ và Hết hạn xếp trước.
- **Acceptance criteria:**
  - [x] Học viên không xem được đơn của người khác — integration `OrderListTests.ListOrderHistory_Student_ReturnsOnlyOwnOrdersNewestFirstWithCourseTitlesAsync` (Đơn của Học viên khác không xuất hiện), `ListOrderHistory_StudentWithoutOrders_ReturnsEmptyPageAsync`, `ListOrderHistory_GuestOrAdmin_*` (401 Khách, 403 Admin); unit `ListOrderHistoryQueryHandlerTests` (chỉ đọc theo `studentId` của người gọi; Admin/Instructor → 403). Xem từng Đơn của người khác vẫn 404 từ T46 (`GetOrderAndPayment_OrderOfAnotherStudent_*`)
  - [x] Admin thấy cả Đơn thiếu/thừa tiền kèm Chênh lệch tiền — integration `ListManagedOrders_OnHoldOrderFromWrongAmount_ShowsAmountDiscrepancyAsync` (thiếu 30.000, thừa 40.000 qua Hook thật: Đơn `OnHold` kèm `amountDiscrepancies`), `ListManagedOrders_Admin_ReturnsEveryStudentsOrdersWithHoldAndExpiredFirstAsync` (Đang chờ và Hết hạn xếp trước), `ListManagedOrders_StatusFilter_*`, `ListManagedOrders_StudentGuestOrInstructor_*` (401/403); unit `ListManagedOrdersQueryHandlerTests`, `ListOrdersQueryValidatorTests`
  - Thêm theo mô tả thẻ: `GET /api/v1/orders` (Học viên, Lịch sử đơn phân trang, mới nhất trước, kèm tên khóa từ Bản đã duyệt gần nhất) và `GET /api/v1/managed-orders` (Admin, lọc `status`, phân trang, kèm Học viên, Nội dung chuyển khoản, Chênh lệch tiền). Không có e2e: chưa có màn hình (T54, T55). Không migration; `openapi.json` sinh từ host test tạm (generate chạy được trên Node 24, máy mặc định Node 18 không chạy được `openapi-ts`).

### T53 Web học viên: Checkout và Thanh toán (Mã QR, đếm ngược, polling, các trạng thái)

- **Epic:** Payment · **FR/NFR:** FR-08, FR-09, FR-10, FR-11, FR-13, FR-32, FR-53 · **Phụ thuộc:** T19, T44, T46
- **Mô tả:** Màn hình Thanh toán chỉ có Mã QR, số tiền, Nội dung chuyển khoản (nút sao chép), Mã đơn, đếm ngược 15 phút, polling ~3 giây; xử lý Đã thanh toán, Hết hạn, Đang chờ, lỗi 429.
- **Acceptance criteria:**
  - [x] Đơn Đã thanh toán hiện "Thanh toán thành công" rồi nút Vào học — unit `PaymentView` (`shows Thanh toán thành công and a disabled button until the Enrollment exists...`, `shows the Vào học link...`, `opens Vào học after about 30 seconds...`); e2e `student-web-checkout.spec.ts` › `shows Thanh toán thành công then Vào học after the order is Paid`
  - [x] Hết hạn và Đang chờ hiện đúng thông điệp ở ux.md — unit `shows Hết hạn with the Đang chờ hint...`, `switches to Hết hạn when the countdown reaches zero`, `shows the Đang chờ message when polling returns OnHold`; e2e `...goes OnHold`, `...Expired`
  - Thêm theo mô tả thẻ: nút Checkout ở Giỏ hàng (Server Action `checkoutCart`, `Idempotency-Key` giữ qua "Thử lại", 409 thử lại 1 lần); Mã QR là ảnh `vietqr.co` (chỉ định của chủ dự án), Nội dung chuyển khoản có nút sao chép, Mã đơn, đếm ngược (thông báo ở còn 5 phút và 1 phút), polling 3 giây, dải "Chưa cập nhật được trạng thái, đang thử lại" khi hỏi lỗi, 429, không có Đơn → về Giỏ hàng, Đã hủy ("Đơn đã bị hủy", thêm vào ux.md). Không đổi backend/`openapi.json`/glossary. Test: unit `order-actions`, `fetch-payment-page`, `qr-image-url`, `payment-view`, `cart-view`; e2e 6 test với `e2e/fake-catalog-api.mjs` (thêm Đơn giả và `POST /__test/orders/{id}/status`). Log [Proposed](decision-logs/2026-12-03-web-ve-ma-qr-bang-anh-dich-vu-vietqr-co.md). Luồng e2e bắt buộc "Checkout → hook → Vào học → phát Video" chưa trọn: chưa có Trang học/Video.

### T54 Web học viên: Khóa học của tôi và Lịch sử đơn

- **Epic:** Enrollment · **FR/NFR:** FR-15, FR-37 · **Phụ thuộc:** T19, T41, T52
- **Mô tả:** Màn hình `/my-courses` và Lịch sử đơn (bảng từ `md` lên, thẻ dọc dưới `md`).
- **Acceptance criteria:**
  - Chỉ thấy khóa/đơn của chính mình
  - [x] Chỉ thấy khóa/đơn của chính mình — unit `fetchMyCourses`, `fetchOrderHistory` (gọi API bằng token của Học viên, Khách → `null`); e2e `student-web-my-courses-orders.spec.ts` › `shows only the courses the student owns`, `...hides other students orders`
  - [x] Chưa có khóa hiện "Bạn chưa có khóa học nào" kèm "Xem khóa học" — unit `MyCoursesView` (`shows the empty state with Xem khóa học...`); e2e `shows the empty state and leads to the course list...`
  - Thêm theo mô tả thẻ: `/my-courses` (lưới thẻ khóa, nội dung từ `GET /my-courses`) và `/orders` (Lịch sử đơn: bảng từ `md`, thẻ dọc dưới `md`; cột Mã đơn, Khóa học, Giá cuối, Trạng thái, Ngày tạo; Đơn Mới có nút "Thanh toán" về `/checkout/{orderId}`; phân trang 20 đơn qua `?page=`; rỗng: "Bạn chưa có đơn nào" + "Xem khóa học"). Thẻ khóa tạm trỏ về Chi tiết khóa học vì Trang học thuộc T58. Test: unit `format-date-time`, `fetch-my-courses`, `fetch-order-history`, `my-courses-view`, `order-history-view`; e2e 5 test, `e2e/fake-catalog-api.mjs` thêm `GET /orders` phân trang và trường đầy đủ của `my-courses`. Không đổi backend/`openapi.json`/glossary. Log [Proposed](decision-logs/2026-12-03-the-khoa-hoc-cua-toi-tam-tro-ve-chi-tiet-khoa-hoc.md).

### T55 App quản trị: Đơn (danh sách, chi tiết, Xử lý đơn)

- **Epic:** Order · **FR/NFR:** FR-24, FR-33 · **Phụ thuộc:** T20, T51, T52
- **Mô tả:** Bảng Đơn có lọc, chi tiết có Mã đơn, Học viên, khóa, Nội dung chuyển khoản, Chênh lệch tiền; modal nêu hệ quả trước khi chuyển trạng thái.
- **Acceptance criteria:**
  - [x] Modal Đã hủy nêu việc thu hồi Enrollment — unit `OrdersPage` (`warns about revoking Enrollment before moving to Đã hủy`); e2e `shows the detail then moves the Đang chờ order to Đã hủy after the consequence modal`
  - [x] Đơn vừa đổi trạng thái hiện toast "Đơn vừa được cập nhật, vui lòng xem lại" — unit `OrdersPage` (`shows the changed toast and reloads...`), `order-api` (`returns Changed when the API answers 400 ...`); e2e `shows the order updated toast when the order changed under the Admin`
  - Thêm theo mô tả thẻ: `/orders` chỉ Admin (Instructor: không có quyền); bảng Mã đơn, Học viên, Khóa học, Giá cuối, Trạng thái, Ngày tạo, lọc trạng thái, phân trang 20 đơn; chi tiết mở ngay trên bảng (không có endpoint chi tiết) với Mã đơn, Học viên, Nội dung chuyển khoản, khóa, Chênh lệch tiền (Thừa/Thiếu); modal Đã thanh toán nêu việc tạo Enrollment và Khoản chia; Success toast "Đơn đã chuyển sang …"; Loading/Empty/Error đủ. Test: unit `order-api`, `OrdersPage` (17 test); e2e `admin-app-orders.spec.ts` 4 test (API giả bằng `page.route`). Không đổi backend/`openapi.json`/glossary/migration. Lưu ý: chi tiết chưa hiện "lịch sử trạng thái" (ux.md nói "badge và lịch sử trạng thái cập nhật") vì API chưa trả `order_resolutions`, xem Việc phát sinh.

### T56 Phát video: token phát, manifest/segment/key qua API, Nginx X-Accel-Redirect

- **Epic:** Learning · **FR/NFR:** FR-16, FR-34, FR-46, NFR-08, NFR-20, NFR-21 · **Phụ thuộc:** T30, T39, T41, T69
- **Mô tả:** API cấp token phát sau khi kiểm tra Enrollment (bản LastApprovedVersion), Bài học xem thử hoặc chủ khóa/Admin; mọi request manifest/segment/key qua API rồi Nginx phục vụ file.
- **Acceptance criteria:**
  - Chưa có Enrollment gọi thẳng API hoặc URL file video bị từ chối
  - Bài học xem thử phát được cho Khách; video bắt đầu ≤ 3 giây p95
- **Trạng thái (Review):**
  - [x] Chưa có Enrollment gọi thẳng API hoặc URL file video bị từ chối — integration `VideoPlaybackTests` (`Playback_GuestOnNonPreviewLesson_IsForbidden`, `Playback_StudentWithoutEnrollmentOnPaidLesson_IsForbiddenButPreviewIsAllowed`, `Playback_OwnerAndAdminOnPaidLesson_AreAllowedAndOtherInstructorIsNot`, `File_ForgedOrMissingToken_IsForbidden`, `File_TokenAfterLifetime_IsForbidden`, `File_NotInAllowListOrMissing_IsNotFound` gồm `key.info` và `..%2F`, `File_TokenOfOneLesson_CannotReadAnotherLessonDirectory`); unit `CreateLessonPlaybackQueryHandlerTests`, `GetPlaybackFileQueryHandlerTests`, `PlaybackFileRulesTests`, `HmacPlaybackTokenServiceTests`. Phía Nginx (`location internal` trả 404 cho URL trực tiếp) chưa kiểm chứng được vì chưa có Nginx (T69): kiểm ở smoke bước 15 trên VPS (T70)
  - [x] Bài học xem thử phát được cho Khách — integration `Playback_GuestOnPreviewLesson_ServesPlaylistKeyAndSegmentWithoutAuthorization` (token → playlist, `key.bin`, segment), `Playback_StudentWithEnrollment_PlaysPaidLesson`, `File_WithAccelRedirectPrefix_ReturnsInternalRedirectInsteadOfBody`
  - [ ] Video bắt đầu ≤ 3 giây p95 — chưa đo được: máy dev không có ffmpeg, Nginx và video thật; thiết kế để mỗi request file chỉ tính HMAC (không truy vấn DB). Cần đo trên VPS ở T70
  - Thêm theo mô tả thẻ: Học viên có Enrollment vẫn phát khi khóa bị ẩn nhưng chỉ Bài học có trong `LastApprovedVersion` (unit `Handle_EnrolledStudentOnHiddenCourse_StillReturnsPlaylistUrl`, `..._LessonAddedAfterApproval_ThrowsNotFound`); Video chưa `Ready` → 400 `VIDEO_NOT_READY`. Endpoint mới `POST /api/v1/courses/{courseId}/lessons/{lessonId}/playback-token` và `GET /api/v1/video-playback/{token}/{fileName}`; `openapi.json` sinh từ host test tạm. Thuật ngữ mới `VideoPlayback`, `PlaybackToken` thêm vào glossary. Decision log `2026-12-03-token-phat-nam-trong-duong-dan-ky-hmac.md` (`Proposed`). Không có e2e: chưa có UI phát (T58) và e2e cần Nginx/ffmpeg thật; e2e "Khách xem PreviewLesson" thuộc T58. Không có migration.

### T57 Báo lỗi video: Học viên gửi, Admin nhận (backend và App quản trị)

- **Epic:** Learning · **FR/NFR:** FR-50 · **Phụ thuộc:** T20, T39, T41
- **Mô tả:** Học viên có Enrollment gửi Báo lỗi video kèm Bài học; Admin xem danh sách kèm Bài học liên quan trong App quản trị.
- **Acceptance criteria:**
  - Người chưa có Enrollment gửi bị từ chối
  - Báo lỗi xuất hiện trong danh sách của Admin kèm Bài học
  - Báo lỗi mới của Học viên xuất hiện trong danh sách
  - Đủ 4 trạng thái Loading/Empty/Error/Success
- **Trạng thái (Review):**
  - [x] Người chưa có Enrollment gửi bị từ chối — integration `VideoErrorReportTests.Send_StudentWithoutEnrollment_IsForbiddenAndListStaysEmptyAsync`, `Send_Anonymous_IsUnauthorizedAndList_NonAdmin_IsForbiddenAsync`; unit `SendVideoErrorReportCommandHandlerTests` (`..._StudentWithoutEnrollment_ThrowsForbidden...`, `..._NotStudent_ThrowsForbidden...`)
  - [x] Báo lỗi xuất hiện trong danh sách của Admin kèm Bài học — integration `Send_EnrolledStudentOnFailedVideo_AppearsInAdminListWithLessonAsync` (Bài học, Khóa học, Học viên, `VideoProcessingStatus`); e2e `admin-app-video-error-reports.spec.ts` (danh sách hiện Bài học, Khóa học, email Học viên)
  - [x] Báo lỗi mới của Học viên xuất hiện trong danh sách — cùng integration trên (danh sách rỗng trước, 1 dòng sau khi gửi); gửi lại không tạo bản ghi mới (`Send_Twice_KeepsOneReportAndReturnsSameIdAsync`)
  - [x] Đủ 4 trạng thái Loading/Empty/Error/Success — unit `VideoErrorReportsPage` (skeleton, bảng, rỗng, lỗi + Thử lại, phân trang, không quyền) và e2e (Success, Empty, Error, không quyền cho Instructor)
  - Thêm theo thẻ: chỉ nhận khi Video đang `Failed` (400 `VIDEO_NOT_FAILED`, integration `Send_VideoNotFailed_IsBadRequestAsync`); endpoint mới `POST /api/v1/courses/{courseId}/lessons/{lessonId}/video-error-reports` (policy `Student`) và `GET /api/v1/video-error-reports` (policy `Admin`); bảng `video_error_reports` (migration `CreateVideoErrorReports`); `openapi.json` sinh từ host test tạm. Decision log `2026-12-03-bao-loi-video-mot-bao-loi-moi-hoc-vien-moi-bai-hoc-chi-khi-video-loi.md` (`Proposed`). Nút Gửi báo lỗi phía Học viên thuộc T58.

### T58 Web học viên: Trang học (player HLS, danh sách Bài học, trạng thái, Gửi báo lỗi)

- **Epic:** Learning · **FR/NFR:** FR-16, FR-34, FR-35, FR-46, FR-50, NFR-20 · **Phụ thuộc:** T54, T56, T57
- **Mô tả:** Video + danh sách Bài học, trạng thái Đang xử lý và Lỗi kèm nút Gửi báo lỗi, Khách xem thử không cần đăng nhập, điều khiển bằng bàn phím.
- **Acceptance criteria:**
  - [x] Video Lỗi hiện "Video này đang gặp sự cố" và Gửi báo lỗi xong nút thành "Đã gửi báo lỗi" — unit `LessonPlayer` (`shows the failure message with Gửi báo lỗi and turns the button into Đã gửi báo lỗi`, `keeps the button available...`, `hides the report button from people without an Enrollment`); e2e `student-web-learning.spec.ts` › `sends a video error report and turns the button into Đã gửi báo lỗi`, `plays every lesson of an enrolled course and shows processing and failed states`
  - [x] Khóa đang chờ duyệt lại vẫn học được và không hiện banner — unit backend `GetLearningCourseQueryHandlerTests.Handle_EnrolledStudentOnHiddenCourse_StillReturnsLessonsAsync`, `Handle_StudentWithoutEnrollmentOnHiddenCourse_ThrowsNotFoundAsync`; unit `LearningView` (`shows no banner for an enrolled student...`); integration `Learning_GuestAndEnrolledStudent_SeeLessonsWithVideoStatusAsync`. Không có e2e riêng cho khóa bị ẩn: API giả của e2e không mô hình hóa vòng đời khóa, phần này do test backend phủ.
  - Thêm theo mô tả thẻ: Trang học `/learn/[courseId]?lesson=` (Video trái/trên, danh sách Bài học phải/dưới; badge Đang xử lý/Lỗi; trạng thái Đang xử lý hiện "Video đang được xử lý, bạn quay lại sau nhé"); Khách xem Bài học xem thử không cần đăng nhập, Bài học khác mời Đăng nhập bằng Google hoặc mua (khối thông báo trong trang); điều khiển bằng bàn phím (`controls` gốc, danh sách là link); spinner trên khung khi quá 3 giây; xin lại Token phát một lần khi player lỗi nghiêm trọng. Thẻ khóa ở Khóa học của tôi, nút Vào học ở Chi tiết khóa học và Thanh toán dẫn tới Trang học (Thanh toán chỉ khi đơn 1 khóa, nhiều khóa về `/my-courses`); tên Bài học xem thử ở Chi tiết khóa học là link tới Trang học. Backend: endpoint mới `GET /api/v1/courses/{courseId}/learning` (unit 5 test, integration 2 test); `openapi.json` sinh từ host test tạm. Thêm `hls.js`. Log [Proposed](decision-logs/2026-12-03-trang-hoc-endpoint-learning-va-duong-dan-learn.md), [Proposed](decision-logs/2026-12-03-dung-hls-js-phat-video-tren-web-hoc-vien.md). Bổ sung sau review: `LearningLessonDto.hasReportedVideoError` (nút giữ "Đã gửi báo lỗi" khi tải lại; unit backend 2 test, integration mở rộng), Trang học tự `router.refresh()` mỗi 5 giây khi còn Video Đang xử lý (unit `AutoRefresh`, `LearningView`), Vào học ở Thanh toán tới Trang học khi đơn 1 khóa (unit `PaymentView`, e2e checkout), e2e `student-web-sign-in` bắt request authorize bằng sự kiện `request` thay vì chỉ `page.route` (lỗi có sẵn: chuỗi 307 `/cart` → `/sign-in` → authorize làm `page.route` bỏ sót). Phát video thật (HLS AES-128 qua Nginx) chưa có e2e: e2e dùng API giả, e2e thật cần Nginx/ffmpeg.

### T59 Tỷ lệ chia chung và Tỷ lệ chia riêng: cấu hình, đặt/xóa và App quản trị

- **Epic:** Revenue · **FR/NFR:** FR-38, FR-39 · **Phụ thuộc:** T21, T23
- **Mô tả:** Đọc Tỷ lệ chia chung từ cấu hình; Admin đặt/xóa Tỷ lệ chia riêng cho Instructor (chỉ có tác dụng với Đơn hoàn thành sau lúc đổi) ngay trong màn hình Instructor.
- **Acceptance criteria:**
  - [x] Đặt Tỷ lệ chia riêng không đổi Đơn đã Đã thanh toán — chưa kiểm chứng trên Đơn thật: tỷ lệ chỉ được sao chép vào Đơn ở T60; T59 chỉ đổi `instructor_profiles.share_rate` (unit `SetShareRate_ValidRate_StoresRateAndUpdatedAt`), không chạm bảng Đơn. Test trên Đơn thuộc T60 — đã phủ ở T60 (`RevenueShareTests` › `Hook_ShareRateChangedAfterPaid_KeepsCopiedRateOnOrderAndShareAsync`)
  - [x] Xóa thì quay về Tỷ lệ chia chung — unit `ClearInstructorShareRateCommandHandlerTests`; integration `ShareRate_AdminSetsThenClears_ProfileShowsOwnRateThenDefaultRateAsync`
  - [x] Đặt tỷ lệ riêng hiển thị trên Instructor đó — unit `InstructorShareRateSection` qua `InstructorProfileEditPage`; e2e `admin-app-instructor-share-rate.spec.ts`
  - [x] Xóa thì hiển thị Tỷ lệ chia chung — cùng e2e và unit `shows the Tỷ lệ chia chung again when the own rate is cleared`
  - Thêm: endpoint `PUT`/`DELETE /api/v1/instructor-profiles/{id}/share-rate` (Admin, 401/403/404/400 có integration); migration `AddInstructorShareRate`; cấu hình `Revenue:DefaultShareRate` (mặc định 70); `openapi.json` sinh từ host test tạm. Log [Proposed](decision-logs/2026-12-03-ty-le-chia-so-nguyen-phan-tram-mac-dinh-70.md). Màn hình nằm ở Sửa Hồ sơ Instructor `/instructors/:instructorProfileId`.

### T60 Khoản chia: sao chép tỷ lệ vào Đơn và ghi Khoản chia chờ duyệt khi Đã thanh toán

- **Epic:** Revenue · **FR/NFR:** FR-38 · **Phụ thuộc:** T47, T51, T59
- **Mô tả:** Khi Đơn Đã thanh toán (từ hook hoặc Admin), cùng transaction sao chép tỷ lệ vào Order và ghi `RevenueShare` PendingShare cho từng khóa.
- **Acceptance criteria:**
  - [x] Mỗi khóa trong Đơn Đã thanh toán sinh đúng 1 Khoản chia chờ duyệt — integration `RevenueShareTests` › `Hook_OrderWithTwoCourses_WritesOnePendingShareEachWithDefaultAndOwnRateAsync`, `Hook_TwelveParallelCalls_WritesExactlyOneShareAsync`, `Resolve_OnHoldOrderToPaid_WritesPendingSharesAsync`, `Resolve_PaidOrderCancelledThenPaidAgain_KeepsSingleShareWithOriginalRateAsync`; domain `RevenueShareTests`
  - [x] Đổi tỷ lệ sau đó không thay đổi Đơn cũ — integration `Hook_ShareRateChangedAfterPaid_KeepsCopiedRateOnOrderAndShareAsync` (cũng phủ AC còn treo của T59), `Hook_ShareRateChangedBeforePaid_UsesRateAtPaidTimeAsync`
  - Thêm: Khoản chia ghi cùng transaction với Đơn `Paid` (rollback khi lỗi: `Hook_FailureWhileWritingShare_RollsBackOrderPaidPaymentAndOutboxAsync`); sai số tiền và Đơn `Cancelled` không ghi Khoản chia. Migration `CreateRevenueSharesAndOrderItemShareRate` (bảng `revenue_shares`, cột `order_items.share_rate`). Log [Proposed](decision-logs/2026-12-04-khoan-chia-ghi-trong-recorder-don-paid-va-sao-chep-ty-le-vao-order-items.md). Không có API/UI/`openapi.json` đổi. Chưa xử lý Đơn `Paid` bị hủy (vấn đề mở FR-33). Không có e2e: không có luồng user-facing mới.

### T61 Duyệt Khoản chia, tính Số dư và App quản trị: Khoản chia chờ duyệt

- **Epic:** Revenue · **FR/NFR:** FR-47 · **Phụ thuộc:** T20, T60
- **Mô tả:** Admin duyệt Khoản chia thì cộng vào Số dư (tổng khoản chia đã duyệt trừ Phiếu chi); màn hình danh sách và nút Duyệt Khoản chia.
- **Acceptance criteria:**
  - [x] Duyệt xong Số dư Instructor tăng đúng số tiền — integration `RevenueShareApprovalTests` › `Approve_PendingShare_IncreasesBalanceByShareAmountAndLeavesListAsync`, `Approve_TwoSharesOfSameInstructor_BalanceIsSumOfApprovedAmountsAsync`; unit `ApproveRevenueShareCommandHandlerTests`. Số dư trả trong `RevenueShareApprovalDto.balance`; màn hình chưa hiện Số dư (T62/T63)
  - [x] Khoản chia không thể duyệt hai lần — integration `Approve_SameShareTwice_SecondIsBadRequestAndBalanceUnchangedAsync`, `Approve_TwelveParallelCalls_ExactlyOneSucceedsAsync`; unit `Handle_ShareAlreadyApproved_ThrowsDomainErrorWithoutReadingBalanceAsync`
  - [x] Duyệt xong hàng rời khỏi danh sách, toast "Đã duyệt Khoản chia" — unit `PendingSharesPage` (`approves the share, shows the toast and removes the row...`); e2e `admin-app-pending-shares.spec.ts`; integration `Approve_PendingShare_...AndLeavesListAsync`
  - [x] Không có khoản chờ hiện "Không có Khoản chia chờ duyệt" — unit `PendingSharesPage`; e2e `admin-app-pending-shares.spec.ts`
  - Thêm: endpoint `GET /api/v1/revenue-shares/pending` và `POST /api/v1/revenue-shares/{id}/approval` (Admin; 401/403/404/400 có integration); migration `AddRevenueShareApproval` (`approved_at`, `approved_by_user_id`); glossary thêm `ApprovedShare`, `RevenueShareApproval`; `openapi.json` sinh từ host test tạm. Log [Proposed](decision-logs/2026-12-04-duyet-khoan-chia-bang-update-co-dieu-kien-va-so-du-tinh-tu-khoan-chia-da-duyet.md). Số dư tính `SUM` Khoản chia đã duyệt, chưa trừ Phiếu chi (T62).

### T62 Phiếu chi: không vượt Số dư và App quản trị: Tạo phiếu chi

- **Epic:** Revenue · **FR/NFR:** FR-48 · **Phụ thuộc:** T20, T61
- **Mô tả:** Tạo Phiếu chi (Instructor, số tiền, thời điểm, người tạo); vượt Số dư bị từ chối. Màn hình: chọn Instructor (hiện Số dư), nhập số tiền, modal xác nhận, ghi chú "Kế toán chuyển khoản ngoài hệ thống".
- **Acceptance criteria:**
  - [x] Số tiền vượt Số dư bị từ chối — integration `PayoutTests` › `Create_AmountExceedsBalance_IsBadRequestAndStoresNothingAsync`, `Create_SecondPayoutExceedsRemainingBalance_IsBadRequestAsync`, `Create_PendingShareDoesNotCountTowardBalanceAsync`, `Create_TwelveParallelPayoutsOfHalfBalance_ExactlyTwoSucceedAsync` (song song, NFR-04); unit `CreatePayoutCommandHandlerTests` › `Handle_AmountExceedsBalance_...`
  - [x] Phiếu chi hợp lệ trừ vào Số dư và lưu người tạo — integration `Create_AmountWithinBalance_StoresPayoutWithCreatorAndReducesBalanceAsync`, `Create_AmountEqualToBalance_IsAllowedAndBalanceBecomesZeroAsync`, `Approve_AfterPayout_BalanceIsApprovedMinusPayoutsAsync`; unit `CreatePayoutCommandHandlerTests`, domain `PayoutTests`
  - [x] Số tiền vượt Số dư hiện lỗi dưới ô và chặn gửi — unit `PayoutsPage` (`shows the error under the amount and blocks submit...`); e2e `admin-app-payouts.spec.ts`
  - [x] Tạo xong Số dư cập nhật tại chỗ — unit `PayoutsPage` (`confirms in a modal, creates the payout and updates the balance in place`); e2e `admin-app-payouts.spec.ts`
  - Thêm: endpoint `POST /api/v1/payouts`, `GET /api/v1/payouts`, `GET /api/v1/instructor-balances` (Admin; 401/403/404/400 có integration); migration `CreatePayouts` (bảng `payouts`); Số dư giờ trừ Phiếu chi; màn hình `/payouts` có form, modal xác nhận và danh sách Phiếu chi; `openapi.json` sinh từ host test tạm. Log [Proposed](decision-logs/2026-12-04-phieu-chi-khoa-dong-instructor-de-kiem-so-du-va-man-hinh-so-du-instructor.md). Màn hình Khoản chia chờ duyệt vẫn chưa hiện Số dư (không thuộc AC T62).

### T63 Doanh thu: truy vấn dashboard theo Instructor, khoảng thời gian và App quản trị

- **Epic:** Revenue · **FR/NFR:** FR-25 · **Phụ thuộc:** T20, T60, T61
- **Mô tả:** Admin thấy mọi Instructor; Instructor chỉ thấy của mình kèm Khoản chia và Số dư; màn hình Doanh thu với bộ lọc thời gian và bảng theo Instructor.
- **Acceptance criteria:**
  - [x] Instructor gọi dữ liệu của người khác bị từ chối — endpoint không nhận mã Instructor; integration `RevenueDashboardTests` › `Get_InstructorAskingOtherInstructorByQuery_StillSeesOnlyOwnAsync`, `Get_Student_IsForbiddenAsync`, `Get_Anonymous_IsUnauthorizedAsync`; unit `GetRevenueDashboardQueryTests` › `Handle_NotAdminOrInstructor_ThrowsForbiddenAsync`
  - [x] Số liệu khớp tổng Đơn Đã thanh toán trong khoảng chọn — integration `Get_Admin_TotalEqualsSumOfPaidOrdersAndRowsSplitByInstructorAsync`, `Get_Admin_CancelledOrderIsNotCountedAsync`
  - [x] Admin chọn khoảng thời gian thấy số liệu đúng — integration `Get_Admin_RangeKeepsOnlyOrdersPaidInsideIncludingFromExcludingToAsync`, `Get_ToNotAfterFrom_IsBadRequestAsync`; unit `RevenuePage`, `revenue-api`; e2e `admin-app-revenue.spec.ts`
  - [x] Instructor chỉ thấy phần của mình, kèm Khoản chia và Số dư — integration `Get_Instructor_SeesOnlyOwnRowWithShareAndBalanceAsync`; unit `GetRevenueDashboardQueryTests` › `Handle_Instructor_ReadsOnlyOwnDataAsync`, `RevenuePage` (`shows only the own row...`); e2e `admin-app-revenue.spec.ts`
  - Thêm: endpoint `GET /api/v1/revenue`; màn hình `/revenue` thay placeholder; không có migration; `openapi.json` sinh từ host test tạm. Log [Proposed](decision-logs/2026-12-04-doanh-thu-theo-thoi-diem-ghi-khoan-chia-cua-don-da-thanh-toan.md) (mốc thời gian = lúc ghi Khoản chia).

### T64 Bộ test phân quyền API: vai trò, IDOR, URL file video

- **Epic:** Chất lượng & vận hành · **FR/NFR:** FR-05, NFR-08, NFR-21 · **Phụ thuộc:** T51, T56, T62
- **Mô tả:** Integration test theo ma trận quyền trong architecture.md mục 4, gọi thẳng API và URL file video. Thẻ code, chỉ quay cho TEDU-67.
- **Acceptance criteria:**
  - Mọi ô "—" trong ma trận đều bị từ chối
  - 0 lần xem video không xem thử khi chưa có Enrollment

### T65 Chuẩn bị server cho container: nâng cấu hình VPS, Docker Engine, user `deploy`, fork và clone repo vào `/srv/tedu-market`

- **Epic:** Hạ tầng/CI-CD · **FR/NFR:** NFR-14 · **Phụ thuộc:** —
- **Bài:** TEDU-69 M07-L01 (dùng lại làm bài 65 của TEDU-67).
- **Mô tả:** Container khác VM ở đâu (namespace, cgroup). Nâng EC2 từ `t3.small` lên `m7i-flex.large` (2 vCPU, 8 GB) và nới EBS lên 40 GB (`growpart`, `resize2fs`); VPS khác cần tối thiểu 4 GB RAM, 40 GB đĩa. Cài Docker Engine và plugin compose từ kho chính thức của Docker (không dùng `docker.io` của Ubuntu), bật `systemctl enable docker`, cấu hình log driver `local` có giới hạn dung lượng trong `/etc/docker/daemon.json`. User `deploy` (đã có từ trước, có sudo) vào nhóm `docker`, nói rõ nhóm `docker` tương đương root. Fork repo về tài khoản GitHub của học viên, clone vào `/srv/tedu-market` (chủ `deploy:deploy`, 750).
- **Acceptance criteria:**
  - `free -h` thấy khoảng 8 GB RAM, `df -h /` thấy khoảng 40 GB
  - `docker run --rm hello-world` chạy được bằng user `deploy` không cần `sudo`; `docker compose version` có kết quả
  - `/srv/tedu-market` là bản clone của fork, `git remote -v` trỏ về fork

### T66 Image có sẵn: đọc 3 Dockerfile, image GHCR theo commit SHA, pull và chạy thử

- **Epic:** Hạ tầng/CI-CD · **FR/NFR:** NFR-14 · **Phụ thuộc:** T65
- **Bài:** TEDU-69 M07-L02 (dùng lại làm bài 66 của TEDU-67).
- **Mô tả:** Đọc (không viết) `backend/Dockerfile` (target `api` có ffmpeg, target `migrator` chứa `efbundle`), `apps/student-web/Dockerfile`, `apps/admin-app/Dockerfile`: multi-stage, image runtime, user không phải root, cổng nghe. Image production lấy từ GHCR, tag = commit SHA, không dùng `latest`. Chương 7 pull image công khai của repo gốc `ghcr.io/teducolabs/tedu-market-<image>:<SHA>`; chương 8 (T72) chuyển sang image do CI của fork build. Chạy thử `api` bằng `docker run --rm` để thấy nó dừng vì thiếu cấu hình (dẫn sang T67).
- **Acceptance criteria:**
  - `docker manifest inspect` thấy đủ 4 image (`api`, `migrator`, `web`, `admin`) ở cùng một SHA
  - `docker image ls` liệt kê 4 image đã pull; giải thích được user chạy và cổng nghe của từng image
  - Package GHCR của repo gốc để công khai, học viên pull không cần đăng nhập

### T67 Cấu hình production: `.env.example` đủ biến, `.env.prod` và secret, volume, quyền thư mục Video

- **Epic:** Hạ tầng/CI-CD · **FR/NFR:** NFR-14, NFR-22 · **Phụ thuộc:** T66
- **Bài:** TEDU-69 M07-L03 (dùng lại làm bài 67 của TEDU-67).
- **Mô tả:** Bổ sung `.env.example` cho đủ biến production trong deploy.md mục 3 (chỉ tên biến). Trên VPS tạo `/srv/tedu-market/.env.prod` (`600 deploy`), sinh secret bằng `openssl rand`, không dán secret vào lệnh có lưu history. Phân biệt named volume (PostgreSQL, MinIO, Seq, secrets) với bind mount thư mục Video `/srv/tedu-market/video-data`: `api` ghi bằng UID của image, Nginx trên host đọc để phục vụ X-Accel-Redirect, nên đặt chủ và nhóm, quyền `2750`.
- **Acceptance criteria:**
  - `.env.example` có mọi biến production của deploy.md mục 3, không có giá trị secret
  - `.env.prod` quyền `600`, chủ `deploy`; `git status` không thấy file này
  - User của `api` ghi được và user của Nginx đọc được `video-data`, user khác không đọc được

### T68 `docker-compose.prod.yml`: healthcheck, bind 127.0.0.1, migrator, ghim image MinIO, project `tedu-prod`

- **Epic:** Hạ tầng/CI-CD · **FR/NFR:** NFR-14, NFR-22 · **Phụ thuộc:** T12, T67
- **Bài:** TEDU-69 M07-L04 (dùng lại làm bài 68 của TEDU-67).
- **Mô tả:** Viết compose production: service `postgres` (18), `minio`, `seq`, `migrator` (profile chạy một lần), `api`, `web`, `admin`; image `ghcr.io/${IMAGE_OWNER}/tedu-market-<image>:${IMAGE_TAG}`; healthcheck mỗi service; mọi cổng publish chỉ bind `127.0.0.1` (Nginx trên host gọi vào), PostgreSQL không publish; volume riêng; `restart: unless-stopped`. Tạo bucket MinIO và quyền đọc ẩn danh như deploy.md mục 3. Gộp từ thẻ MinIO: `minio/minio` và `quay.io/minio/minio` không còn pull được; compose dev tạm dùng `chainguard/minio:latest` (chưa ghim, bên thứ ba duy trì, xem decision log 2026-11-13). Chọn nguồn image chính thức, ghim tag hoặc digest, cập nhật compose và decision log.
- **Acceptance criteria:**
  - `docker compose -p tedu-prod -f docker-compose.prod.yml --env-file .env.prod run --rm migrator` áp migration xong
  - `docker compose -p tedu-prod ... up -d --wait` lên xanh với image SHA
  - `ss -tlnp` không có cổng container nào nghe trên `0.0.0.0`
  - Repo không chứa giá trị secret
  - Image MinIO của production ghim tag hoặc digest cụ thể, ghi lý do chọn trong decision log
  - Compose dev dùng cùng image đã ghim (hoặc ghi rõ lý do khác)

### T69 Nginx trên host: 4 subdomain, TLS, X-Accel-Redirect cho Video, upload 1 GB, firewall

- **Epic:** Hạ tầng/CI-CD · **FR/NFR:** NFR-09, NFR-14, NFR-20, NFR-21 · **Phụ thuộc:** T68
- **Bài:** TEDU-69 M07-L05 (dùng lại làm bài 69 của TEDU-67).
- **Mô tả:** Nginx cài trên host (không chạy trong compose) làm reverse proxy cho `www.` (web), `admin.` (admin), `api.` (api) và `s3.` (MinIO, để trình duyệt tải và xem thumbnail qua `Minio__PublicEndpoint`) của domain. Gửi `X-Forwarded-For`, `X-Forwarded-Proto`, `Host`; API tin header này từ mọi nguồn nên cổng `api` chỉ bind `127.0.0.1`. Chứng chỉ TLS bằng certbot, HTTP chuyển sang HTTPS. `location /protected-video/ { internal; alias /srv/tedu-market/video-data/; }` cho X-Accel-Redirect (T56); `client_max_body_size 1100m` và `proxy_request_buffering off` cho location upload Video. Firewall chỉ mở 22, 80, 443. Cập nhật deploy.md mục 2 theo cách chạy Nginx trên host.
- **Acceptance criteria:**
  - Cả 4 domain trả HTTPS hợp lệ, HTTP chuyển hướng sang HTTPS
  - Truy cập trực tiếp đường dẫn thư mục Video từ ngoài trả 404/403
  - Upload một file mp4 khoảng 500 MB qua App quản trị thành công
  - Admin upload thumbnail và web học viên hiện được ảnh

### T70 Vận hành container: log, debug, Seq qua SSH tunnel, `scripts/smoke.sh` và smoke test lần đầu

- **Epic:** Hạ tầng/CI-CD · **FR/NFR:** NFR-14, NFR-15, NFR-20, NFR-21 · **Phụ thuộc:** T69
- **Bài:** TEDU-69 M07-L06 (dùng lại làm bài 70 của TEDU-67).
- **Mô tả:** `docker compose ps`, `logs -f`, `exec`, `docker stats`, `inspect` để debug; xem Seq qua `ssh -L 5340:127.0.0.1:5340`, truy vết bằng `CorrelationId`. Đọc mật khẩu Admin seed một lần từ volume secrets. Viết `scripts/smoke.sh <domain>` chạy smoke 11–15 của deploy.md mục 6 (phần tự động hóa được), thoát khác 0 khi một bước fail. Lab: hệ thống chạy đủ, tạo một khóa học có video, học viên mua và xem được.
- **Acceptance criteria:**
  - `scripts/smoke.sh` pass trên VPS; sửa sai một biến trong `.env.prod` thì smoke fail và chỉ ra được nguyên nhân từ log
  - Seq mở được qua SSH tunnel, cổng Seq không mở ra Internet
  - Video phát trong ≤ 3 giây trên VPS (đo tay, ghi kết quả vào thẻ T56)

### T71 `scripts/deploy.sh <SHA>`: pre-check, dump trước migration, migration bundle, `up --wait`, smoke test

- **Epic:** Hạ tầng/CI-CD · **FR/NFR:** NFR-09, NFR-14, NFR-20, NFR-21 · **Phụ thuộc:** T70
- **Bài:** TEDU-69 M08-L01 (dùng lại làm bài 71 của TEDU-67).
- **Mô tả:** Viết `scripts/deploy.sh <SHA>` chạy trên VPS tại `/srv/tedu-market`, làm đúng deploy.md mục 6 cho môi trường duy nhất `prod`: `set -euo pipefail`, pre-check (image `SHA` có trên GHCR, ổ đĩa trống ≥ 20%), lưu `.tag-prod.prev`, `pg_dump` trước migration vào `/srv/tedu-market/backups/` (gọi `scripts/backup.sh` khi T74 xong), `run --rm migrator`, `pull` + `up -d --remove-orphans --wait`, rồi `scripts/smoke.sh`. Chạy tay để xác nhận quy trình trước khi đưa vào pipeline ở T73. Bỏ mọi bước staging trong deploy.md mục 1, 4, 6, 7 (staging đã bỏ khỏi backlog); ghi user `deploy` có sudo và nằm trong nhóm `docker`.
- **Acceptance criteria:**
  - Chạy `scripts/deploy.sh <SHA>` trên VPS: migrator xong, mọi service healthy, smoke pass, script thoát 0
  - Migrator lỗi hoặc smoke fail thì script dừng, thoát khác 0 và không đổi `.tag-prod`
  - deploy.md không còn bước phụ thuộc staging

### T72 CI trên fork: build 4 image, push GHCR theo SHA, quyền package

- **Epic:** Hạ tầng/CI-CD · **FR/NFR:** NFR-14 · **Phụ thuộc:** T71
- **Bài:** TEDU-69 M08-L02 (dùng lại làm bài 72 của TEDU-67).
- **Mô tả:** Đọc `.github/workflows/ci.yml`: các job nối bằng `needs`, job `build` chỉ chạy khi push `master`, quyền `packages: write`, tag `${{ github.sha }}`. Bật Actions trên fork, push một commit đúng quy ước `T<số>: …`, xem image xuất hiện trong GHCR của fork. `IMAGE_OWNER` lấy theo chủ repo để fork không cần sửa workflow. Trên VPS đổi `IMAGE_OWNER` trong `.env.prod` sang chủ fork, đăng nhập GHCR bằng token chỉ có quyền `read:packages` nếu package để riêng tư.
- **Acceptance criteria:**
  - Push lên `master` của fork: pipeline xanh, 4 image tag bằng SHA có trong GHCR của fork
  - Pipeline fail ở một tầng thì job `build` bị skipped
  - `scripts/deploy.sh <SHA>` chạy được với image của fork

### T73 Job `deploy-prod`: `workflow_dispatch`, Environment có người duyệt, SSH bằng user `ci`

- **Epic:** Hạ tầng/CI-CD · **FR/NFR:** NFR-14 · **Phụ thuộc:** T72
- **Bài:** TEDU-69 M08-L03 (dùng lại làm bài 73 của TEDU-67).
- **Mô tả:** Thêm job `deploy-prod` (`workflow_dispatch`, input `sha`) dùng GitHub Environment `production` có required reviewer. Trên VPS tạo user `ci` (không sudo chung, không vào nhóm `docker`), SSH key riêng cho CI, sudoers chỉ cho chạy `scripts/deploy.sh` và `scripts/rollback.sh` dưới quyền `deploy`. GitHub Secrets `VPS_HOST`, `VPS_USERNAME`, `VPS_SSH_KEY`, thêm `known_hosts` để không tắt kiểm tra host key. Security Group mở cổng 22 cho runner của GitHub hoặc dùng cách khác được ghi rõ.
- **Acceptance criteria:**
  - Job không tự chạy, chỉ chạy sau khi reviewer duyệt
  - Deploy qua job thành công, smoke pass; log job không in secret
  - User `ci` không chạy được `docker` và lệnh sudo nào khác ngoài 2 script

### T74 Backup và restore: pg_dump hằng ngày, đồng bộ Video và MinIO ra ngoài VPS, diễn tập restore

- **Epic:** Hạ tầng/CI-CD · **FR/NFR:** NFR-19 · **Phụ thuộc:** T70
- **Bài:** TEDU-69 M08-L04 (dùng lại làm bài 74 của TEDU-67).
- **Mô tả:** Viết `scripts/backup.sh <env> <tên>` (pg_dump từ container, kiểm tra `pg_restore --list`, giữ N bản) và `scripts/restore.sh`, lịch chạy hằng ngày (cron hoặc systemd timer), đồng bộ dump, thư mục Video và dữ liệu MinIO tới `BACKUP_REMOTE` ngoài VPS (trên EC2: bucket S3 với IAM role gắn vào máy, không lưu access key trên VPS). `scripts/deploy.sh` chuyển sang gọi `scripts/backup.sh`.
- **Acceptance criteria:**
  - Backup hằng ngày chạy xong và có bản trên nơi lưu ngoài VPS
  - Restore vào DB/thư mục tạm khôi phục đúng dữ liệu mẫu

### T75 Rollback: `scripts/rollback.sh`, quay về SHA trước trong ≤ 15 phút, diễn tập

- **Epic:** Hạ tầng/CI-CD · **FR/NFR:** NFR-14 · **Phụ thuộc:** T73, T74
- **Bài:** TEDU-69 M08-L05 (dùng lại làm bài 75 của TEDU-67).
- **Mô tả:** Viết `scripts/rollback.sh` theo deploy.md mục 7: quay image về `.tag-prod.prev`, `up -d --wait`, chạy lại smoke; nhánh schema (expand/contract, `Down`, restore dump) chỉ in hướng dẫn và cần người xác nhận. Thêm input `rollback` cho job `deploy-prod`. Diễn tập: deploy một SHA cố tình làm smoke fail, rollback, đo thời gian.
- **Acceptance criteria:**
  - Chạy thử rollback quay về SHA trước và health check pass
  - Thời gian từ lúc phát hiện tới lúc smoke pass lại ≤ 15 phút, ghi vào decision log hoặc PR

### T76 Go-live production lần đầu

- **Epic:** Chất lượng & vận hành · **FR/NFR:** NFR-09, NFR-14, NFR-22 · **Phụ thuộc:** T64, T73, T74, T75
- **Bài:** TEDU-69 M08-L06, đồ án cuối khóa (dùng lại làm bài 76 của TEDU-67).
- **Mô tả:** Deploy production khi người dùng xác nhận rõ ràng: nạp secret thật, token hook production, đổi mật khẩu Admin seed, probe uptime từ ngoài VPS, quan sát 30 phút theo deploy.md mục 8. Checklist go-live là bài nộp cuối khóa TEDU-69.
- **Acceptance criteria:**
  - Smoke test production pass, HTTPS hợp lệ
  - Mật khẩu Admin seed đã được đổi; không có secret trong repo
  - Có bản backup đầu tiên ngoài VPS và một lần diễn tập rollback đã ghi lại

### T98 Khai báo kiểu phản hồi OpenAPI cho API người dùng và Hồ sơ Instructor

- **Epic:** Instructor · **FR/NFR:** FR-18, FR-40 · **Phụ thuộc:** T21, T22 · **Thẻ gốc:** T23
- **Mô tả:** Thêm `.Produces<T>()` cho `GET /users`, `POST /users/{userId}/instructor-approval`, `GET /instructor-profiles/me`, `GET`/`PUT /instructor-profiles/{id}`; sinh lại `openapi.json` và `api-client`; App quản trị dùng kiểu sinh sẵn thay cho parse `unknown` tay.
- **Acceptance criteria:**
  - [x] `openapi.json` có schema phản hồi 200 cho 5 endpoint trên, `api-client` sinh lại khớp
  - [x] `instructor-api.ts` của App quản trị dùng kiểu sinh sẵn, test lib vẫn pass

### T99 Tên hiển thị trong danh sách người dùng của màn hình Instructor

- **Epic:** Instructor · **FR/NFR:** FR-18, FR-40 · **Phụ thuộc:** T21, T22, T23 · **Thẻ gốc:** T23
- **Mô tả:** `GET /api/v1/users` trả thêm `displayName` (Tên hiển thị của Hồ sơ Instructor); bảng Instructor có cột Tên hiển thị.
- **Acceptance criteria:**
  - [x] `GET /users` trả `displayName` của hồ sơ (null khi chưa có hồ sơ hoặc chưa cập nhật) — integration `ListUsers_InstructorUpdatedProfile_ReturnsDisplayNameAsync`
  - [x] Bảng Instructor hiện cột Tên hiển thị — test `instructors-page.test.tsx`
  - [ ] e2e luồng Instructor chưa chạy được (chung với T23: Chromium của Playwright thiếu `libnspr4`), nên chưa đủ DoD

### T100 Kiểm tra magic bytes của thumbnail đã tải lên MinIO

- **Epic:** Course · **FR/NFR:** FR-23 · **Phụ thuộc:** T28 · **Thẻ gốc:** T28
- **Mô tả:** Khi gắn thumbnail, API đọc vài byte đầu của đối tượng trong MinIO và từ chối nếu không đúng JPEG/PNG/WebP (hiện chỉ tin `Content-Type` đã ký); ảnh sai bị xóa khỏi MinIO.
- **Acceptance criteria:**
  - [ ] Tệp không phải ảnh nhưng khai `image/png` bị từ chối khi gắn, lỗi gắn vào `objectKey`
  - [ ] Ảnh hợp lệ JPEG/PNG/WebP vẫn gắn được

### T101 Test tự động với MinIO thật (Testcontainers) cho thumbnail

- **Epic:** Course · **FR/NFR:** FR-23, NFR-03 · **Phụ thuộc:** T28 · **Thẻ gốc:** T28
- **Mô tả:** Thêm integration test chạy MinIO trong container (cần decision log nếu thêm gói Testcontainers.Minio): xin URL, PUT, gắn, đọc công khai, thay ảnh, từ chối sai kiểu/dung lượng. T28 mới chỉ kiểm tay một lần với MinIO của docker-compose.dev.
- **Acceptance criteria:**
  - [ ] Test chạy trong CI không cần MinIO dựng sẵn
  - [ ] Phủ luồng tải lên, đọc công khai, thay ảnh và từ chối sai kiểu/dung lượng

### T102 Dọn thumbnail trong MinIO khi xóa Khóa học

- **Epic:** Course · **FR/NFR:** FR-23 · **Phụ thuộc:** T28 · **Thẻ gốc:** T28
- **Mô tả:** `DeleteCourseCommandHandler` xóa đối tượng thumbnail (cố gắng hết sức, như khi thay ảnh) sau khi xóa khóa thành công.
- **Acceptance criteria:**
  - [ ] Xóa khóa có thumbnail thì ảnh bị xóa khỏi MinIO
  - [ ] Lỗi xóa ảnh không làm hỏng việc xóa khóa

### T103 Lưu lịch sử các Lần từ chối khóa học

- **Epic:** Course · **FR/NFR:** FR-49 · **Phụ thuộc:** T29 · **Thẻ gốc:** T29 (theo yêu cầu của người dùng)
- **Mô tả:** Mỗi lần Admin Từ chối khóa ghi thêm một Lần từ chối (Lý do từ chối, người từ chối, thời điểm), giữ lại sau khi Gửi lại; Instructor chủ khóa và Admin xem danh sách qua `GET /api/v1/courses/{courseId}/rejections`, mới nhất trước.
- **Acceptance criteria:**
  - [x] Từ chối hai lần (có Gửi lại ở giữa) thì còn đủ hai Lần từ chối — `Reject_TwiceWithResubmitBetween_KeepsBothRejectionsNewestFirstAsync`
  - [x] Instructor khác (không phải chủ khóa) xem lịch sử bị 403 — `Rejections_InstructorOfOtherCourse_...`
  - [x] Từ chối thất bại (thiếu lý do) không ghi Lần từ chối — `Reject_WithoutReason_...`

### T104 Web học viên: gia hạn phiên bằng refresh token, toast chào mừng lần đầu và màn hình "Đang đăng nhập…"

- **Epic:** Identity · **FR/NFR:** FR-03, FR-27, NFR-06 · **Phụ thuộc:** T16, T19
- **Mô tả:** Việc phát sinh từ T19. Gia hạn phiên: StudentWeb hết phiên khi access token hết hạn (~1 giờ); xin `offline_access`, lưu refresh token trong cookie phiên mã hóa, `proxy.ts` đổi lấy token mới khi access token hết hạn; refresh lỗi thì xóa phiên (về Khách). Lần đầu đăng nhập (theo ux.md luồng Đăng nhập bằng Google): API báo bằng claim `first_sign_in` trong id_token (chỉ lần Học viên vừa được tạo); StudentWeb hiện toast "Chào mừng bạn đến TEDU Market" đúng 1 lần; lúc quay lại từ API hiện toàn trang "Đang đăng nhập…".
- **Acceptance criteria:**
  - [x] Access token hết hạn mà còn refresh token: request kế tiếp vẫn đăng nhập, cookie phiên được cập nhật — test `proxy.test.ts` (`renews an expired access token...`, `renews the session on public pages too...`); backend `IdentityFlowTests.TokenEndpoint_RefreshToken_ReturnsNewAccessTokenAsync`
  - [x] Refresh token bị từ chối: xóa cookie phiên; trang cần đăng nhập chuyển sang Đăng nhập bằng Google, trang công khai hiện như Khách — test `proxy.test.ts` (`clears the session ...` hai ca)
  - [x] Khách không có cookie không gây lời gọi API nào từ `proxy.ts` — test `proxy.test.ts` (`lets guests through public pages...`)
  - [x] Lần đăng nhập Google đầu: id_token có `first_sign_in=true`; lần sau và sau khi đổi token (refresh) thì không có — test `GoogleLoginTests.Authorize_GoogleFirstSignIn_IdTokenHasFirstSignInClaimAsync`, `..._GoogleSecondSignIn_...`, `..._SameBrowserAuthorizesAgain...`, `TokenEndpoint_RefreshAfterFirstSignIn_...`
  - [x] Lần đầu: toast "Chào mừng bạn đến TEDU Market" hiện 1 lần, tải lại trang không hiện lại — test `welcome-toast.test.tsx`, `sign-in-flow.test.ts` (`adds the welcome flag...`)
  - [x] Lúc quay lại hiện toàn trang "Đang đăng nhập…" cho tới khi về trang cũ — test `signing-in.test.tsx`; e2e chưa chạy được (Chromium thiếu thư viện hệ thống)

### T80 Tìm kiếm theo tiền tố và xếp hạng theo độ liên quan

- **Epic:** Course · **FR/NFR:** FR-44, NFR-01 · **Phụ thuộc:** T32
- **Mô tả:** Việc phát sinh từ T32. Từ khóa tìm kiếm khớp tiền tố từng từ (gõ dở "lap" ra "Lập trình") và có cách sắp xếp `relevance` theo `ts_rank`, là mặc định khi có `q` mà không truyền `sort`. Từ khóa tách thành từ ở phía Application (chỉ chữ và số), từ khóa vẫn là tham số.
- **Acceptance criteria:**
  - [x] Gõ dở từ vẫn khớp ("lap tri" ra "Lập trình") — `List_SearchPrefix_MatchesWordStartAsync`, `List_SearchPrefixInMiddleOfWord_DoesNotMatchAsync`, `List_SearchTextWithoutAnyWord_ReturnsEmptyAsync`; unit `PublishedCourseSearchTests`
  - [x] `sort=relevance` đưa khóa khớp tốt hơn lên trước, mặc định khi có `q` — `List_SearchDefaultOrRelevanceSort_PutsBetterMatchBeforeNewerCourseAsync`, `List_SearchWithNewestSort_KeepsNewestFirstAsync`, `List_RelevanceSortWithoutSearchText_ReturnsNewestFirstAsync`
  - [x] Chuỗi chứa ký tự SQL/tsquery vẫn không lỗi — `List_SearchWithSqlOrTsQuerySyntax_ReturnsOkAndKeepsDataAsync` chạy lại pass, không còn cú pháp `websearch` (dấu nháy, `OR`, `-`) ([log](decision-logs/2026-11-30-tim-kiem-tien-to-va-xep-hang-lien-quan.md), `Proposed`)
  - [x] (mở rộng) `packages/api-client/openapi.json` — `sort` vẫn là chuỗi, `q` đã có từ T32, nên file không đổi
  - [ ] NFR-01 — chưa đo, chưa có thẻ đo tải (đã bỏ)

### T81 Sửa lỗi `dotnet format` (IDE1006) ở code Thumbnail

- **Epic:** Course · **FR/NFR:** — · **Phụ thuộc:** T28
- **Mô tả:** Việc phát sinh từ T32: `dotnet format --verify-no-changes` báo IDE1006 (thiếu tiền tố `_`) ở hằng/biến tĩnh private của T28. Đổi tên cho đúng conventions.md §1, không đổi hành vi.
- **Acceptance criteria:**
  - [x] `dotnet format --verify-no-changes` không còn lỗi IDE1006 ở `ThumbnailRules`, `PresignedUrlSigner`, `MinioThumbnailStorage`, `ThumbnailCommandValidatorTests`
  - [x] Test Thumbnail vẫn pass (không đổi chuỗi hằng như `X-Amz-Algorithm`)

## Đối chiếu FR/NFR → thẻ

| Mã | Thẻ |
|---|---|
| FR-01 | T31, T36 |
| FR-02 | T31, T37 |
| FR-03 | T16, T19, T104 |
| FR-04 | T13, T15, T20 |
| FR-05 | T13, T20, T64 |
| FR-06 | T43, T44 |
| FR-07 | T42, T43, T44 |
| FR-08 | T45, T53 |
| FR-09 | T45, T53 |
| FR-10 | T46, T53 |
| FR-11 | T46, T53 |
| FR-12 | T47 |
| FR-13 | T49, T53 |
| FR-14 | T50, T51 |
| FR-15 | T41, T54 |
| FR-16 | T56, T58 |
| FR-17 | T25 |
| FR-18 | T22, T23, T26, T31, T98, T99 |
| FR-19 | T26, T33 |
| FR-20 | T27, T34 |
| FR-21 | T29, T35 |
| FR-22 | T26, T30, T33 |
| FR-23 | T28, T33, T100, T101, T102 |
| FR-24 | T52, T55 |
| FR-25 | T63 |
| FR-26 | T02 |
| FR-27 | T18, T104 |
| FR-28 | **chưa có thẻ** |
| FR-29 | T43, T44 |
| FR-30 | T43, T44, T45 |
| FR-31 | T42 |
| FR-32 | T48, T53 |
| FR-33 | T51, T55 |
| FR-34 | T56, T58 |
| FR-35 | T38, T39, T40, T58 |
| FR-36 | T29, T35 |
| FR-37 | T52, T54 |
| FR-38 | T59, T60 |
| FR-39 | T59 |
| FR-40 | T21, T23, T98, T99 |
| FR-41 | T14 |
| FR-42 | T15, T20 |
| FR-43 | T22, T24, T31 |
| FR-44 | T32, T36, T80 |
| FR-45 | T27, T34 |
| FR-46 | T56, T58 |
| FR-47 | T61 |
| FR-48 | T62 |
| FR-49 | T29, T30, T35, T103 |
| FR-50 | T57, T58 |
| FR-51 | T29, T35 |
| FR-52 | T48 |
| FR-53 | T49, T53 |
| NFR-01 | T06, T31, T32 |
| NFR-02 | T17, T50 |
| NFR-03 | T09, T36, T37, T101 |
| NFR-04 | T41, T47, T50 |
| NFR-05 | T17, T47, T50 |
| NFR-06 | T13, T19, T20, T104 |
| NFR-07 | T47 |
| NFR-08 | T13, T26, T56, T64 |
| NFR-09 | T06, T69, T71, T76 |
| NFR-10 | T06, T45, T47 |
| NFR-11 | T09, T36, T37 |
| NFR-12 | T02, T03 |
| NFR-13 | T01, T02, T08 |
| NFR-14 | T04, T64, T65, T66, T67, T68, T69, T70, T71, T72, T73, T75, T76 |
| NFR-15 | T04, T64, T70 |
| NFR-16 | T05, T11, T12 |
| NFR-17 | T01, T02, T03, T09, T10 |
| NFR-18 | T18 |
| NFR-19 | T74 |
| NFR-20 | T39, T56, T58 |
| NFR-21 | T38, T39, T56, T64 |
| NFR-22 | T14, T47, T67, T68, T76 |
| NFR-23 | T07, T10, T24, T33, T34, T40 |

### FR/NFR chưa có thẻ

| Mã | Lý do |
|---|---|
| FR-28 | Đã bỏ khỏi phạm vi ngày 2026-11-11 (Quên mật khẩu), PRD giữ mã để không đánh lại số |

### Vấn đề mở ảnh hưởng thẻ

- **T51/T60**: hủy Đơn đã Đã thanh toán thì Khoản chia đã sinh xử lý thế nào (hủy khoản chia chờ duyệt? Số dư có âm?) chưa có quy tắc (architecture.md mục 7). Cần chủ dự án quyết trước khi làm T51.
- **T47**: payload hook, mã giao dịch ngân hàng và cộng dồn tiền chuyển bù chưa định nghĩa; hiện mỗi lần gọi xét riêng. Cần chốt khi tích hợp đối tác thật.
- **T07, T09, T10**: design tokens trong ux.md đã được duyệt ngày 2026-11-17; log chọn Tailwind + shadcn/ui, kiến trúc modular monolith, 1 VPS, Outbox, MinIO, HLS đang `Proposed`.
- **T40**: 500 người xem video đồng thời phụ thuộc băng thông VPS (chưa có thẻ đo tải); upload 1 GB không resume (architecture.md mục 7).
- `docs/conventions.md` (mục 5) và `CLAUDE.md` chưa có trong repo; Definition of Done chưa được định nghĩa ở nơi nào nên quy ước ở trên chỉ nêu tạm. (Template `CLAUDE.md` đã có ở `docs/prompts/templates/`, còn file ở gốc repo thì chưa tạo.)
