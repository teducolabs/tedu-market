# Deploy — TEDU Market

Nguồn: NFR trong [prd.md](prd.md), [architecture.md](architecture.md) mục 2 (Tech Stack), 4 (Bảo mật), 7 (Rủi ro). Hosting: [1 VPS](decision-logs/2026-11-11-chay-1-vps-docker-compose-nginx.md), [staging cùng VPS](decision-logs/2026-11-11-staging-cung-vps-production-compose-rieng.md).
Repo hiện chưa có code: tên file, service, endpoint dưới đây là **quy ước đích**; khi code khác thì sửa file này trước.

## 1. Môi trường

| | Local | Staging | Production |
|---|---|---|---|
| Mục đích | Dev, test | Thử migration, smoke, e2e trước production | Người dùng thật |
| Compose | `docker-compose.dev.yml` | `docker-compose.prod.yml`, project `tedu-stg` | cùng file, project `tedu-prod` |
| Domain | `localhost` | `www-stg` / `admin-stg` / `api-stg` | `www` / `admin` / `api` (3 subdomain, HTTPS) |
| Database | PostgreSQL 18 container, dữ liệu bỏ được | DB riêng, dữ liệu giả | DB riêng, backup hằng ngày |
| Config | `appsettings.Development.json`, `.env.local` | `.env.stg` | `.env.prod` |
| Thanh toán | hook gọi tay | hook gọi tay với token staging | `X-API-Token` production |

Staging không bao giờ dùng dữ liệu hoặc secret của production.

## 2. Hạ tầng

Một VPS, Docker Compose, Nginx theo subdomain (khớp architecture.md mục 1, 2). Thư mục triển khai `/srv/tedu-market` (user `deploy`, không sudo).

| Thành phần | Chạy ở | Ghi chú |
|---|---|---|
| Api + BackgroundService (Outbox, hết hạn đơn, ffmpeg) | container `api` | không có worker riêng |
| StudentWeb | container `web` | Next.js standalone |
| AdminApp | container `admin` (Nginx không đặc quyền, SPA fallback, cổng 8080) | SPA |
| PostgreSQL 18, MinIO, Seq | container, volume riêng mỗi môi trường | Seq và MinIO console chỉ bind `127.0.0.1`, vào bằng SSH tunnel |
| Thư mục Video | volume ngoài wwwroot, Nginx `internal` | chỉ phục vụ qua X-Accel-Redirect (T56): ví dụ `location /protected-video/ { internal; alias /srv/video-data/; }` với `/srv/video-data` là volume Video gắn vào Nginx (cùng nội dung `VideoStorage__RootPath` của `api`) và `VideoPlayback__AccelRedirectPrefix=/protected-video/`; Nginx phải giữ header CORS và `Cache-Control` API đã đặt (kiểm trên staging, bổ sung `add_header` nếu mất) |
| Upload Video (`PUT /api/v1/courses/*/lessons/*/video`) | Nginx `client_max_body_size 1100m` và `proxy_request_buffering off` cho location này | thân request là file mp4 tới 1 GB; Kestrel đã nâng giới hạn riêng endpoint (T38) |
| Image | GHCR, tag = commit SHA | không deploy tag `latest` |

## 3. Biến môi trường / secret

- Lưu: `.env.stg`, `.env.prod` trên VPS (`chmod 600`, owner `deploy`) và GitHub Actions Secrets. **Không commit** (`.env*`, `secret.json` đã trong `.gitignore`). Repo chỉ có `.env.example` chứa tên biến và giá trị mặc định không bí mật, chia 4 khối: (1) bắt buộc mọi môi trường, (2) bắt buộc ở staging/production, (3) tùy chọn, để trống thì tắt tính năng, (4) có mặc định, để dạng comment, bỏ `#` để ghi đè. `.env.stg`/`.env.prod` chỉ cần khối 1 và 2 (cộng khối 3 nếu bật tính năng).
- Local: `cp .env.example .env.local`, tự sinh giá trị giả (`openssl rand -hex 32`). Không xin secret staging/production để chạy local. `scripts/env-local.sh` (dùng trong `pnpm dev`) bỏ các biến để trống để không đè mặc định của `appsettings.Development.json`.
- Giá trị cố định trong container (khối 4: `Minio__Endpoint`, `Seq__ServerUrl`, `VideoStorage__RootPath`, `VideoPlayback__AccelRedirectPrefix`, `Minio__AccessKey`/`SecretKey` = `MINIO_*`) đặt trong `environment:` của `api` ở `docker-compose.prod.yml` dạng `${VAR:-mặc định}`: không cần khai trong `.env.prod`, khai thì ghi đè.
- Mật khẩu Admin seed (NFR-22): sinh ngẫu nhiên khi `api` khởi động lần đầu (sau khi migrator đã áp migration), ghi `secret.json` trong volume secrets; đường dẫn đổi được bằng `AdminSeed__SecretFilePath`. Đọc 1 lần: `docker compose -p tedu-prod exec api cat /app/secrets/secret.json`, cất vào trình quản lý mật khẩu, đổi mật khẩu khi đăng nhập lần đầu.
- Log và output của agent không được in giá trị secret.

| Biến | Dùng cho |
|---|---|
| `ConnectionStrings__Default`, `POSTGRES_PASSWORD` | PostgreSQL |
| `Revenue__DefaultShareRate` | Tỷ lệ chia chung (%), số nguyên 0-100, không bí mật; mặc định `70` |
| `PaymentHook__ApiToken` | `X-API-Token` của hook (NFR-07) |
| `VideoPlayback__SigningKey` | ký Token phát video (HMAC-SHA256, sinh bằng `openssl rand -hex 32`; đổi khóa thì mọi Token phát đang dùng mất hiệu lực; local đặt trong `.env.local`, không có giá trị mặc định) |
| `VideoPlayback__AccelRedirectPrefix` | tiền tố vị trí nội bộ của Nginx cho X-Accel-Redirect (vd `/protected-video/`; không bí mật); để trống thì `api` tự stream file (dev) |
| `VideoPlayback__TokenLifetime` | hạn Token phát, dạng `hh:mm:ss` (không bí mật; mặc định `04:00:00`) |
| `VideoStorage__RootPath` | thư mục Video trên đĩa của container `api` (mặc định `video-data` tính từ thư mục chạy); production trỏ vào volume Video ngoài wwwroot. File mp4 gốc vừa upload nằm ở `sources/`, kết quả HLS AES-128 ở `hls/` (cùng volume, T39) |
| `Minio__AccessKey`, `Minio__SecretKey` | thumbnail: ký presigned URL và kiểm tra ảnh đã tải lên; mặc định bằng `MINIO_ACCESS_KEY`/`MINIO_SECRET_KEY` (compose prod, `scripts/env-local.sh`) |
| `Minio__Endpoint` | URL MinIO mà API gọi tới (`/health/ready`, kiểm tra ảnh; không bí mật; mặc định `http://localhost:9000`) |
| `Minio__PublicEndpoint`, `Minio__Bucket` | URL MinIO mà trình duyệt gọi tới để tải/xem thumbnail (bỏ trống thì dùng `Minio__Endpoint`) và tên bucket (mặc định `thumbnails`); bucket phải tồn tại và cho phép đọc ẩn danh (dev: `docker-compose.dev.yml` tự tạo qua `minio-bucket`/`minio-policy`; prod: làm tương tự bằng `mc mb` và `mc anonymous set download`), CORS cho phép `PUT` từ origin AdminApp |
| `Google__ClientId`, `Google__ClientSecret` | đăng nhập Google; trong Google Cloud Console đăng ký redirect URI `https://<domain API>/signin-google`; thiếu 1 trong 2 thì tắt đăng nhập Google |
| `Resend__ApiKey`, `Resend__FromAddress` | email (NFR-18); `FromAddress` dạng `TEDU Market <no-reply@domain>` với domain đã xác minh ở Resend; thiếu 1 trong 2 thì email ở lại Outbox rồi `Failed` sau 5 lần thử |
| `Notification__StudentWebUrl` | URL công khai của StudentWeb, gốc liên kết `/courses` trong email (không bí mật; mặc định `http://localhost:3000`) |
| `OpenIddict__EncryptionKey`, `OpenIddict__SigningKey` | token OIDC |
| `AdminApp__RedirectUris__0`, `AdminApp__PostLogoutRedirectUris__0` | redirect URI sau đăng nhập/đăng xuất của client OIDC `admin-app`: `https://<domain admin>/auth/callback` và `https://<domain admin>/` (không bí mật; thêm `__1`... nếu nhiều URI) |
| `StudentWeb__RedirectUris__0`, `StudentWeb__PostLogoutRedirectUris__0` | như trên cho client `student-web`: `https://<domain web>/sign-in/callback` và `https://<domain web>/` |
| `Cors__AllowedOrigins` | origin AdminApp, StudentWeb, ngăn bởi dấu phẩy (NFR-09) |
| `Seq__ServerUrl`, `Seq__ApiKey` | log |
| `StudentWeb__SessionSecret`, `StudentWeb__OidcClientSecret` | session phía server (`SessionSecret` ≥ 32 ký tự, sinh bằng `openssl rand -hex 32`); `api` cũng đọc `StudentWeb__OidcClientSecret` để đăng ký client `student-web` (cùng giá trị với StudentWeb) |
| `API_URL` | URL công khai của API cho container `web` (redirect sang `/connect/authorize`, đổi code ở `/connect/token`; không bí mật, đọc lúc chạy) |
| `SITE_URL` | URL công khai của StudentWeb cho canonical, Open Graph, robots (không bí mật; đọc lúc chạy, mặc định `http://localhost:3000`) |
| `IMAGE_TAG` | tag image cần chạy |
| `VPS_HOST`, `VPS_USERNAME`, `VPS_SSH_KEY` (chỉ GitHub Secrets) | CI SSH, key riêng cho CI |
| `BACKUP_REMOTE`, `BACKUP_REMOTE_KEY` (chỉ trên VPS) | đích backup ngoài VPS |

Container `admin` không có biến môi trường lúc chạy: SPA suy ra URL API từ origin của chính nó (đổi nhãn đầu `admin`/`admin-stg` thành `api`/`api-stg`, khớp bảng domain mục 1) nên một image dùng cho cả staging và production; biến build `VITE_API_URL` (không bí mật) ghi đè khi domain không theo quy ước. Origin của `admin` phải có trong `Cors__AllowedOrigins`.

`api` đăng ký client OIDC `admin-app` (public, PKCE) và `student-web` (confidential) lúc khởi động từ các biến `AdminApp__*`, `StudentWeb__*`; thiếu `AdminApp__RedirectUris` hoặc thiếu `StudentWeb__RedirectUris`/`StudentWeb__OidcClientSecret` thì client tương ứng bị bỏ qua (có log cảnh báo) và không đăng nhập được.

Đăng nhập Google khi chạy local: `appsettings.json` để trống `Google:ClientId`/`Google:ClientSecret` (đăng nhập Google tắt, `/account/google` trả 404). Tạo OAuth client riêng cho local trong Google Cloud Console (loại Web application), đăng ký redirect URI `http://localhost:<cổng API>/signin-google`, rồi đặt `Google__ClientId`, `Google__ClientSecret` trong `.env.local` hoặc biến môi trường của shell chạy `api`. Không điền giá trị thật vào file `appsettings*.json`, không dùng OAuth client của staging/production.

`OpenIddict__EncryptionKey` là chuỗi base64 từ 32 byte trở lên (vd `openssl rand -base64 32`). `OpenIddict__SigningKey` là khóa riêng RSA ≥ 2048 bit định dạng PKCS#8, dạng PEM hoặc base64 của DER (vd `openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:2048 -outform DER | base64 -w0`); OpenIddict không nhận khóa ký đối xứng. Thiếu hoặc sai định dạng thì API không khởi động ngoài môi trường Development.

API tin header `X-Forwarded-For` và `X-Forwarded-Proto` từ mọi nguồn (OpenIddict cần scheme https). Vì vậy Nginx phải gửi hai header này (`proxy_set_header X-Forwarded-Proto $scheme;`, `proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;`) và cổng của container `api` không được publish ra ngoài, chỉ Nginx trong mạng compose gọi tới.

Tài khoản nhận QR nằm trong mục `Payment` của `appsettings.json` (`Payment__BankBin`, `Payment__AccountNumber`, `Payment__AccountName`), không phải secret; để trống thì endpoint Thanh toán trả 500, nên staging/production phải điền.

## 4. Build & CI/CD

GitHub Actions, các job nối bằng `needs`; tầng nào fail thì job sau skipped, không có ngoại lệ, không `continue-on-error`.

1. `unit`: `dotnet test --filter Category=Unit --settings backend/coverage.runsettings --collect:"XPlat Code Coverage"`; Domain + Application phủ ≥ 70% (NFR-16), dưới ngưỡng thì fail.
2. `integration`: `dotnet test --filter Category=Integration` (Testcontainers, PostgreSQL thật; gồm test race hook/checkout, NFR-04). Chỉ chạy khi `unit` pass.
3. `e2e`: dựng compose trên runner, chạy `pnpm --filter e2e test` (đăng ký → mua → hook → Enrollment → phát video). Chỉ chạy khi `integration` pass.
4. `build`: `pnpm turbo build --filter=...[origin/master]`, `docker build` 4 image (api, web, admin, migrator; Dockerfile: `backend/Dockerfile` target `api`/`migrator`, `apps/student-web/Dockerfile`, `apps/admin-app/Dockerfile`, context = thư mục gốc), push GHCR tag `${GITHUB_SHA}`.
5. `deploy-stg`: tự chạy trên `master` khi 1–4 pass (mục 6).
6. `deploy-prod`: job `workflow_dispatch` dùng GitHub Environment `production` có required reviewer; không tự chạy.

Pull request chỉ chạy bước 1–3. Lighthouse SEO ≥ 90 (NFR-11) chạy trên staging sau `deploy-stg`; dưới ngưỡng thì không lên production.

## 5. Database migration

- Công cụ: EF Core migrations, chạy bằng **migration bundle** trong image riêng, không `dotnet ef database update` trên server.
- Sinh bundle: `dotnet ef migrations bundle --project src/Infrastructure --startup-project src/Api --self-contained -o efbundle`.
- Xem SQL trước khi merge: `dotnet ef migrations script <from> <to> --idempotent`. Migration khóa bảng lớn (Order, Course) phải chạy ngoài giờ cao điểm.
- Mọi migration phải có `Down` chạy được **hoặc** kế hoạch rollback ghi trong PR (restore từ dump bước 6.3). Thiếu cả hai thì không lên production.
- Đổi schema theo expand/contract: thêm cột/bảng ở bản N, bỏ cột cũ ở bản N+1, để image N-1 vẫn chạy được trên schema mới (bắt buộc cho rollback mục 7).
- Local: `docker compose --env-file .env.local -f docker-compose.dev.yml up -d`, đặt `ConnectionStrings__Default` (cùng `POSTGRES_PASSWORD` trong `.env.local`), rồi `cd backend && dotnet tool restore` (ghim `dotnet-ef` 10.0.15 trong `backend/dotnet-tools.json`) và `dotnet ef database update --project src/TeduMarket.Infrastructure --startup-project src/TeduMarket.Api`. Staging và production: bundle trong bước 6.

## 6. Quy trình deploy

Chạy cho staging trước, xong mới tới production. `ENV` = `stg` | `prod`; `SHA` = commit đã qua CI; mọi lệnh chạy trên VPS tại `/srv/tedu-market`.

**Pre-check**
1. Pipeline của `SHA` xanh đủ unit, integration, e2e: `gh run list --commit $SHA --json conclusion,name`.
2. Chỉ production: staging đã chạy đúng `SHA`, smoke staging pass, Lighthouse đạt.
3. Chỉ production: backup mới hơn 24 giờ **và** vừa tạo dump trước migration: `./scripts/backup.sh prod pre-$SHA` (pg_dump + kiểm tra `pg_restore --list`).
4. Migration mới đã có `Down` hoặc kế hoạch rollback (mục 5). Ổ đĩa trống ≥ 20%: `df -h /srv`.
5. Lưu tag đang chạy để rollback: `cp .tag-$ENV .tag-$ENV.prev` (file `.tag-$ENV` chứa `IMAGE_TAG` hiện tại).

**Build**
6. Image đã có từ CI: `docker manifest inspect ghcr.io/<org>/tedu-market-api:$SHA` (và `web`, `admin`, `migrator`). Không build trên VPS.

**Migrate**
7. `echo $SHA > .tag-$ENV && export IMAGE_TAG=$SHA && docker compose -p tedu-$ENV -f docker-compose.prod.yml --env-file .env.$ENV run --rm migrator`. Lỗi thì dừng, không deploy, đi mục 7.

**Deploy**
8. `docker compose -p tedu-$ENV -f docker-compose.prod.yml --env-file .env.$ENV pull`
9. `docker compose -p tedu-$ENV -f docker-compose.prod.yml --env-file .env.$ENV up -d --remove-orphans --wait --wait-timeout 120` (`--wait` chờ healthcheck; quá hạn thì coi như fail).
10. `docker image prune -f`

**Smoke test** (`SUF` = rỗng cho production, `-stg` cho staging)
11. `curl -fsS https://api$SUF.<domain>/health/ready` → 200 (kiểm tra PostgreSQL, MinIO).
12. `curl -fsS https://api$SUF.<domain>/api/v1/courses?page=1` → 200, dưới 300 ms.
13. `curl -fsSI https://www$SUF.<domain>/courses` → 200; `https://admin$SUF.<domain>` → 200; HTTP chuyển hướng sang HTTPS (NFR-09).
14. Hook sai token: `curl -s -o /dev/null -w '%{http_code}' -X POST https://api$SUF.<domain>/api/v1/payments/hook -H 'X-API-Token: sai'` → 400 `INVALID_TOKEN`.
15. Mở 1 Lesson xem thử, video phát trong ≤ 3 giây; request manifest không token → bị từ chối (NFR-20, NFR-21); `curl -s -o /dev/null -w '%{http_code}' https://api$SUF.<domain>/api/v1/video-playback/sai/playlist.m3u8` → 403, và đường dẫn nội bộ `https://api$SUF.<domain>/protected-video/hls/x/playlist.m3u8` → 404 (location `internal`).
16. Fail bất kỳ bước 11–15: rollback ngay (mục 7), không "xem thêm".

Ngắt ngắn khi `up -d` thay container là chấp nhận được (NFR-14); nên tránh deploy lúc nhiều đơn `New` đang chờ thanh toán (xem Seq trước).

## 7. Rollback

Rollback ngay khi: migrate lỗi; `--wait` quá hạn; smoke 11–15 fail; tỷ lệ 5xx > 2% trong 10 phút đầu; Outbox tồn đọng (Paid → Enrollment > 30 giây, NFR-02); lỗi mất dữ liệu hoặc lộ quyền (NFR-08, NFR-21). Mục tiêu quay về bản cũ trong 15 phút để giữ ngân sách ~7,3 giờ ngừng/tháng của NFR-14.

**Staging và production (cùng các bước, đổi `ENV`)**
1. Quay image: `export IMAGE_TAG=$(cat .tag-$ENV.prev); cp .tag-$ENV.prev .tag-$ENV && docker compose -p tedu-$ENV -f docker-compose.prod.yml --env-file .env.$ENV up -d --wait`.
2. Schema: nếu migration theo expand/contract thì image cũ chạy được, bỏ qua. Nếu có `Down`: `docker compose ... run --rm migrator --migration <TênMigrationTrước>`. Nếu không: restore dump trước migration (bước 3).
3. Restore dump (chỉ khi bắt buộc, chấp nhận mất dữ liệu ghi từ lúc dump; **cần người dùng xác nhận** nếu là production): `docker compose -p tedu-$ENV stop api web && ./scripts/restore.sh $ENV pre-$SHA && docker compose -p tedu-$ENV start api web`.
4. Chạy lại smoke 11–15, ghi sự cố và nguyên nhân vào PR hoặc decision log.

**Mất VPS (NFR-19, RTO ≤ 4 giờ, RPO ≤ 24 giờ)**: dựng VPS mới, cài Docker, clone repo, đặt `.env.prod` từ trình quản lý mật khẩu, `./scripts/restore.sh prod latest` (pg_dump hằng ngày + thư mục Video và MinIO sync từ `BACKUP_REMOTE`), `up -d`, trỏ lại DNS. Diễn tập mỗi quý và ghi thời gian thực tế; chưa diễn tập thì NFR-19 chưa được coi là đạt.

## 8. Monitoring sau deploy

Quan sát 30 phút sau mỗi deploy production, ghi kết quả vào PR/commit.
1. Log lỗi (Seq qua tunnel `ssh -L 5340:127.0.0.1:5340 deploy@<vps>`): `@Level = 'Error'` từ lúc deploy; truy vết bằng `CorrelationId` (NFR-15). Có lỗi mới lặp lại là tín hiệu rollback.
2. Health: `/health/live` (process sống) và `/health/ready` (PostgreSQL, MinIO) trả 200; probe từ ngoài VPS mỗi phút, alert khi fail 3 lần liên tiếp (NFR-14).
3. Nghiệp vụ: Outbox không tồn đọng quá 30 giây (NFR-02); hook trả 200/400 như mong đợi, không có 500; Order quá hạn được quét (FR-32).
4. Tài nguyên: CPU, RAM, ổ đĩa < 80% (ffmpeg tranh CPU, staging chung VPS); alert đĩa vì Video và backup lớn nhanh.
5. Hằng ngày: backup chạy xong và đồng bộ ra ngoài VPS (RPO 24 giờ); thiếu backup là alert mức production; hạn mức Resend gói free (NFR-18); chứng chỉ TLS còn ≥ 14 ngày (NFR-09).
6. Alert gửi về kênh chủ dự án chọn (chưa chốt — hỏi trước khi cấu hình).

## 9. Quy tắc cho agent

Production chỉ deploy khi người dùng xác nhận rõ ràng trong phiên hiện tại (xem CLAUDE.md mục 8). Staging được tự deploy nếu pipeline cho phép.
