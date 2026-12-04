# Domain Glossary — TEDU Market

Nơi chốt DUY NHẤT 1 tên cho mỗi khái niệm nghiệp vụ, và là bảng map duy nhất giữa tên hiển thị (UI copy, tài liệu) và tên trong code.

## Vai trò

| Hiển thị | Code | Định nghĩa | KHÔNG gọi là | Liên quan |
|---|---|---|---|---|
| Học viên | `Student` | Người đăng nhập Google, mua và học khóa học. Tài khoản tạo ở lần đăng nhập đầu. | người học, người dùng, user, khách hàng | Khách, Enrollment, Instructor |
| Instructor | `Instructor` | Học viên được Admin duyệt, tạo khóa học và bài học của mình, xem doanh thu và khoản chia. | người dạy, giảng viên, giáo viên, teacher | Hồ sơ Instructor, Duyệt Instructor, Khoản chia |
| Admin | `Admin` | Quản trị toàn hệ thống: duyệt, sửa mọi khóa, xử lý đơn, tạo phiếu chi. Tài khoản đầu tạo bằng seeding. | quản trị viên, administrator | App quản trị, Phiếu chi |
| Khách | `Guest` | Người chưa đăng nhập; xem được danh sách, chi tiết khóa học và bài học xem thử. | visitor, người lạ, anonymous | Học viên, Bài học xem thử |

## Ứng dụng

| Hiển thị | Code | Định nghĩa | KHÔNG gọi là | Liên quan |
|---|---|---|---|---|
| Web học viên | `StudentWeb` | Website Next.js công khai (SEO) cho Khách và Học viên: duyệt, mua, học. | web Student, storefront, trang người học | Học viên, Khách |
| App quản trị | `AdminApp` | Ứng dụng React cho Admin và Instructor quản lý nội dung, đơn, doanh thu. | admin panel, CMS, backoffice, dashboard | Admin, Instructor |

## Catalog

| Hiển thị | Code | Định nghĩa | KHÔNG gọi là | Liên quan |
|---|---|---|---|---|
| Khóa học | `Course` | Sản phẩm bán, gồm thông tin, giá, các bài học; thuộc 1 Instructor và 1 Category. | sản phẩm, course (trên UI), lớp học | Bài học, Category, Instructor |
| Bài học | `Lesson` | Đơn vị nội dung trong khóa học, gắn 1 video; có thứ tự. | Lesson (trên UI), bài giảng, tiết học | Khóa học, Video, Bài học xem thử |
| Bài học xem thử | `PreviewLesson` | Bài học được đánh dấu cho xem không cần mua, kể cả Khách. | free lesson, bài miễn phí, demo | Bài học, Khách |
| Tiêu đề bài học | `LessonTitle` | Tên hiển thị của Bài học, thuộc Bài học; bắt buộc, tối đa 200 ký tự. Khác "Tiêu đề khóa học". | tên bài, name, Title (của Bài học) | Bài học |
| Thứ tự bài học | `LessonOrder` | Vị trí của Bài học trong Khóa học, số nguyên liên tục từ 1; Instructor/Admin sắp xếp lại được. | số thứ tự, index, position, sort order | Bài học, Khóa học |
| Video | `Video` | File mp4 (tối đa 1 GB) của bài học, mã hóa bằng ffmpeg, lưu static folder có phân quyền. | clip, media | Bài học, Báo lỗi video |
| Category | `Category` | Nhóm phân loại khóa học do Admin quản lý, dùng để lọc danh sách. | danh mục, chuyên mục, thể loại | Khóa học |
| Tiêu đề khóa học | `Title` | Tên hiển thị của Khóa học, thuộc Khóa học; bắt buộc, tối đa 200 ký tự. | tên khóa, name, tên sản phẩm | Khóa học |
| Mô tả khóa học | `Description` | Đoạn văn bản thuần giới thiệu Khóa học, thuộc Khóa học; tùy chọn, tối đa 5000 ký tự. | giới thiệu khóa, nội dung khóa, summary | Khóa học |
| Slug | `Slug` | Chuỗi chữ thường không dấu, nối bằng gạch ngang, sinh từ Tiêu đề khóa học lúc tạo; duy nhất, không đổi khi sửa Tiêu đề; dùng trong `/courses/[slug]`. | url, đường dẫn, alias | Khóa học, Chi tiết khóa học |
| Giá | `Price` | Giá niêm yết của Khóa học bằng đồng, số nguyên không âm; trước khi áp Coupon. Khác "Giá cuối". | giá gốc, cost, đơn giá | Khóa học, Giá cuối |
| Hồ sơ Instructor | `InstructorProfile` | Thông tin hiển thị của Instructor trên khóa học; tạo khi Admin duyệt Instructor. | profile, tài khoản Instructor | Instructor, Duyệt Instructor |
| Tên hiển thị | `DisplayName` | Tên của Instructor hiện trên khóa học, thuộc Hồ sơ Instructor; bắt buộc khi cập nhật, tối đa 100 ký tự, trống tới lần cập nhật đầu. | tên, họ tên, username | Hồ sơ Instructor |
| Giới thiệu | `Biography` | Đoạn giới thiệu Instructor trong Hồ sơ Instructor; tùy chọn, tối đa 2000 ký tự. | bio, mô tả, tiểu sử | Hồ sơ Instructor |
| Ảnh đại diện | `AvatarUrl` | Đường dẫn http/https tới ảnh Instructor trong Hồ sơ Instructor; tùy chọn, chưa hỗ trợ upload. | avatar, hình đại diện, ảnh profile | Hồ sơ Instructor |
| Từ khóa tìm kiếm | `SearchText` | Chuỗi Khách/Học viên nhập ở Danh sách khóa học để tìm Khóa học Đã đăng theo Tiêu đề khóa học, Mô tả khóa học và Tiêu đề bài học; tùy chọn, tối đa 200 ký tự; gõ không dấu vẫn khớp; truyền qua tham số `q` của `GET /courses`. | từ khóa, query, keyword, search | Danh sách khóa học, Khóa học |
| Thumbnail | `Thumbnail` | Ảnh đại diện của Khóa học (JPEG, PNG hoặc WebP, tối đa 2 MB), thuộc Khóa học; tùy chọn; tải thẳng lên MinIO bằng presigned URL, Khóa học giữ khóa đối tượng (`ThumbnailKey`) và hiển thị qua `ThumbnailUrl`. | ảnh khóa, ảnh bìa, banner, cover, hình khóa học | Khóa học |

## Vòng đời khóa học

| Hiển thị | Code | Định nghĩa | KHÔNG gọi là | Liên quan |
|---|---|---|---|---|
| Chưa đăng | `Draft` | Trạng thái khóa học mới tạo hoặc chưa gửi duyệt; không hiện công khai. | nháp, bản nháp | Chờ duyệt (khóa học) |
| Chờ duyệt (khóa học) | `PendingApproval` | Khóa đã gửi duyệt, cần ≥1 bài học; ẩn với Khách. Khác "Khoản chia chờ duyệt". | đang duyệt, pending review | Duyệt khóa học, Khoản chia chờ duyệt |
| Đã đăng | `Published` | Khóa được Admin duyệt (hoặc Admin tự đăng) và hiện ở danh sách công khai. | public, đã duyệt (khóa học), live | Duyệt khóa học |
| Bị từ chối | `Rejected` | Khóa bị Admin từ chối kèm lý do; Instructor xem lý do và gửi lại. | không duyệt, bị trả về | Lý do từ chối, Gửi lại |
| Duyệt khóa học | `CourseApproval` | Admin duyệt khóa đang chờ để đăng, hoặc từ chối kèm lý do bắt buộc. | phê duyệt khóa, publish | Chờ duyệt (khóa học), Bị từ chối |
| Lý do từ chối | `RejectionReason` | Nội dung bắt buộc Admin nhập khi từ chối khóa; Instructor xem được. | ghi chú duyệt, feedback | Bị từ chối |
| Gửi lại | `Resubmit` | Instructor đưa khóa bị từ chối trở lại trạng thái chờ duyệt. | nộp lại, submit lại | Bị từ chối |
| Lần từ chối | `CourseRejection` | Bản ghi một lần Admin từ chối khóa (Lý do từ chối, người từ chối, thời điểm); giữ lại sau khi Gửi lại; Instructor chủ khóa và Admin xem được, mới nhất trước. | lịch sử duyệt, log từ chối, rejection log | Bị từ chối, Lý do từ chối, Gửi lại |
| Bản đã duyệt gần nhất | `LastApprovedVersion` | Phiên bản khóa đã được duyệt; Học viên đã có Enrollment vẫn học bản này khi khóa chờ duyệt lại hoặc bị từ chối. | bản cũ, bản công khai | Enrollment, Chờ duyệt (khóa học) |
| Duyệt Instructor | `InstructorApproval` | Admin gán role Instructor cho người đã đăng ký; hồ sơ Instructor được tạo. | cấp quyền Instructor, nâng cấp tài khoản | Instructor, Hồ sơ Instructor |

## Mua hàng

| Hiển thị | Code | Định nghĩa | KHÔNG gọi là | Liên quan |
|---|---|---|---|---|
| Giỏ hàng | `Cart` | Danh sách khóa học Học viên định mua; mỗi Học viên 1 giỏ; Checkout thì chuyển thành Đơn. | giỏ, basket | Đơn, Coupon |
| Coupon | `Coupon` | Mã giảm giá theo %, có thời hạn và giới hạn khóa học; chỉ Admin tạo. | mã giảm giá, voucher, khuyến mãi | Giỏ hàng |
| Mã Coupon | `CouponCode` | Chuỗi Học viên nhập để áp Coupon, thuộc Coupon; 3-32 ký tự chữ, số, gạch ngang hoặc gạch dưới, lưu viết hoa; duy nhất không phân biệt hoa thường. | mã giảm giá, voucher code, mã khuyến mãi | Coupon, Giỏ hàng |
| Phần trăm giảm | `DiscountPercent` | Mức giảm của Coupon theo %, số nguyên từ 1 đến 100, tính trên Giá của từng khóa được áp dụng. | % khuyến mãi, tỷ lệ giảm | Coupon, Số tiền giảm |
| Hạn dùng | `ExpiresAt` | Thời điểm Coupon hết hiệu lực, thuộc Coupon; bắt buộc; từ thời điểm này trở đi Coupon báo hết hạn. Khác "Hết hạn" của Đơn. | ngày hết hạn, thời hạn | Coupon |
| Khóa học áp dụng | `CouponCourse` | Giới hạn khóa của Coupon: áp dụng mọi Khóa học (`AppliesToAllCourses`) hoặc chỉ một số Khóa học được chọn (ít nhất 1). | khóa được giảm, phạm vi Coupon | Coupon, Khóa học |
| Số tiền giảm | `DiscountAmount` | Số tiền được trừ khỏi tổng Giá của giỏ khi áp Coupon: tổng, theo từng khóa được áp dụng, của Giá × Phần trăm giảm làm tròn xuống đồng. Giá cuối = tổng Giá − Số tiền giảm. | tiền giảm, giá giảm | Coupon, Giá cuối |
| Checkout | `Checkout` | Hành động Học viên chuyển giỏ hàng thành đơn (có idempotency key). | đặt hàng, thanh toán giỏ | Giỏ hàng, Đơn |
| Đơn | `Order` | Bản ghi mua một hay nhiều khóa học của 1 Học viên, kèm trạng thái và tổng tiền. | đơn hàng, Order (trên UI), hóa đơn | Checkout, Thanh toán, Enrollment |
| Mới | `New` | Trạng thái đơn vừa tạo, chưa thanh toán, còn hạn 15 phút. | Pending, chưa thanh toán | Hết hạn, Đang chờ |
| Đang chờ | `OnHold` | Trạng thái đơn thiếu/thừa tiền hoặc có tiền về sau Hết hạn/Đã hủy, chờ Admin xử lý. | Pending, treo, bất thường | Chênh lệch tiền, Xử lý đơn |
| Đã thanh toán | `Paid` | Trạng thái đơn đã thu đủ tiền; kích hoạt Enrollment và Khoản chia. | Hoàn thành, Completed, Paid (trên UI) | Enrollment, Khoản chia |
| Đã hủy | `Cancelled` | Trạng thái đơn bị Admin hủy hoặc tự hủy sau 1 giờ Hết hạn; thu hồi Enrollment nếu có. | huỷ, Canceled, bị hủy | Xử lý đơn, Enrollment |
| Hết hạn | `Expired` | Trạng thái đơn chưa thanh toán quá 15 phút; chờ Admin xử lý, 1 giờ sau tự hủy. | quá hạn, timeout | Đã hủy, Đang chờ |
| Xử lý đơn | `OrderResolution` | Admin chuyển đơn ở bất kỳ trạng thái sang Đã thanh toán hoặc Đã hủy. | duyệt đơn, xác nhận đơn | Đơn, Đang chờ |
| Enrollment | `Enrollment` | Quyền học 1 khóa của 1 Học viên, tạo đúng 1 lần khi đơn Đã thanh toán; mỗi khóa mua 1 lần. | quyền học, đăng ký học, ghi danh, khóa đã mua | Học viên, Khóa học, Đơn |

## Thanh toán

| Hiển thị | Code | Định nghĩa | KHÔNG gọi là | Liên quan |
|---|---|---|---|---|
| Thanh toán | `Payment` | Việc Học viên chuyển khoản cho 1 đơn theo mã QR; hệ thống chưa tích hợp cổng thanh toán thật. | giao dịch, transaction | Mã QR, Hook thanh toán |
| Mã QR | `PaymentQr` | Mã VietQR hiển thị số tiền, tài khoản nhận (từ cấu hình) và nội dung chuyển khoản của đơn. | QR code, mã VietQR | Thanh toán, Nội dung chuyển khoản |
| Nội dung chuyển khoản | `TransferContent` | Chuỗi duy nhất gắn với 1 đơn, dùng để hook đối chiếu đơn. | mã thanh toán, mã đơn chuyển khoản | Mã QR, Hook thanh toán |
| Hook thanh toán | `PaymentHook` | Endpoint báo "tiền về", yêu cầu header X-API-Token; gọi lại nhiều lần chỉ Paid một lần. | webhook, callback, IPN | X-API-Token, Chênh lệch tiền |
| X-API-Token | `X-API-Token` | Token cấp riêng cho hook thanh toán, gửi qua header cùng tên; thiếu hoặc sai thì từ chối. | API key, secret key, bearer token | Hook thanh toán |
| Chênh lệch tiền | `AmountDiscrepancy` | Phần tiền thừa hoặc thiếu so với tổng đơn, ghi nhận khi hook báo sai số tiền. | sai tiền, lệch tiền | Đang chờ, Hook thanh toán |

## Doanh thu Instructor

| Hiển thị | Code | Định nghĩa | KHÔNG gọi là | Liên quan |
|---|---|---|---|---|
| Doanh thu | `Revenue` | Tổng tiền đơn Đã thanh toán, xem theo Instructor và khoảng thời gian trên dashboard. | thu nhập, sales | Khoản chia |
| Tỷ lệ chia chung | `DefaultShareRate` | Tỷ lệ chia mặc định lấy từ cấu hình hệ thống, áp cho Instructor không có tỷ lệ riêng. | tỷ lệ mặc định, commission chung | Tỷ lệ chia riêng |
| Tỷ lệ chia riêng | `InstructorShareRate` | Tỷ lệ Admin đặt cho 1 Instructor; chỉ áp cho đơn Đã thanh toán sau lúc đổi. | tỷ lệ riêng lẻ, commission riêng | Tỷ lệ chia chung, Khoản chia |
| Khoản chia | `RevenueShare` | Phần doanh thu của Instructor tính cho từng khóa trong đơn; tỷ lệ được sao chép vào đơn lúc Đã thanh toán. | phần chia, chia sẻ doanh thu, hoa hồng | Đơn, Số dư |
| Khoản chia chờ duyệt | `PendingShare` | Trạng thái khoản chia mới ghi nhận, chờ Admin duyệt. Khác "Chờ duyệt (khóa học)". | pending share | Khoản chia, Số dư |
| Khoản chia đã duyệt | `ApprovedShare` | Trạng thái Khoản chia sau khi Admin Duyệt Khoản chia; được tính vào Số dư. Khác "Khoản chia chờ duyệt". | đã chia, approved share | Khoản chia, Số dư |
| Duyệt Khoản chia | `RevenueShareApproval` | Admin duyệt một Khoản chia chờ duyệt để cộng vào Số dư của Instructor; mỗi Khoản chia chỉ duyệt được một lần. | phê duyệt khoản chia, xác nhận khoản chia | Khoản chia chờ duyệt, Số dư |
| Số dư | `Balance` | Tổng khoản chia đã duyệt trừ tổng phiếu chi của Instructor, tính trong hệ thống. | tài khoản Instructor, ví | Khoản chia, Phiếu chi |
| Phiếu chi | `Payout` | Bản ghi Admin tạo (Instructor, số tiền, thời điểm, người tạo) để kế toán chuyển khoản ngoài hệ thống; không vượt số dư. | lệnh chi, chuyển tiền, rút tiền | Số dư, Admin |

## Học tập

| Hiển thị | Code | Định nghĩa | KHÔNG gọi là | Liên quan |
|---|---|---|---|---|
| Khóa học của tôi | `MyCourses` | Trang `/my-courses` liệt kê các khóa Học viên có Enrollment. | thư viện, khóa đã mua | Enrollment, Học viên |
| Trạng thái xử lý video | `VideoProcessingStatus` | Trạng thái Video của bài học sau upload: đang xử lý (ffmpeg chạy nền), sẵn sàng, hoặc lỗi (hiện thông báo và nút gửi Báo lỗi video). | trạng thái encode, trạng thái upload | Video, Báo lỗi video |
| Báo lỗi video | `VideoErrorReport` | Báo cáo Học viên gửi Admin khi video bài học lỗi xử lý ffmpeg. | bug report, feedback, khiếu nại | Video, Bài học, Admin |
| Phát video | `VideoPlayback` | Việc API cho phép xem Video của Bài học sau khi kiểm tra quyền (Enrollment theo Bản đã duyệt gần nhất, Bài học xem thử, chủ khóa hoặc Admin); playlist, khóa và segment chỉ tải được qua Token phát. | stream, xem video, play | Token phát, Video, Enrollment |
| Token phát | `PlaybackToken` | Chuỗi có chữ ký, hết hạn sau 4 giờ, API cấp cho một Bài học đã qua kiểm tra quyền và nằm trong đường dẫn tải playlist; không chứa dữ liệu người dùng, ai có token đều tải được đến khi hết hạn. | link video, stream key, URL video, token video | Phát video, Video |

## Thông báo

| Hiển thị | Code | Định nghĩa | KHÔNG gọi là | Liên quan |
|---|---|---|---|---|
| Email chào mừng | `WelcomeEmail` | Email gửi qua Resend đúng 1 lần cho Học viên ngay sau lần đăng nhập Google đầu tiên: xác nhận tài khoản đã tạo bằng email Google đó và liên kết tới `/courses`; không có bước xác thực email riêng. | email đăng ký, email xác nhận, email xác thực | Học viên, Đăng nhập bằng Google |

## Màn hình và nhãn thao tác

Tên màn hình/nhãn dùng trên UI mà chưa thuộc khái niệm nghiệp vụ nào ở trên (nguồn: [ux.md](ux.md)). Màn hình trùng tên khái niệm (Giỏ hàng, Thanh toán, Khóa học của tôi, Đơn, Doanh thu, Phiếu chi, Báo lỗi video, Category, Coupon...) dùng đúng tên khái niệm đó.

| Hiển thị | Code | Định nghĩa | KHÔNG gọi là | Liên quan |
|---|---|---|---|---|
| Danh sách khóa học | `CourseList` | Màn hình `/courses` của Web học viên: lọc Category, sắp xếp, tìm kiếm. | trang chủ khóa học, catalog, shop | Khóa học, Category |
| Chi tiết khóa học | `CourseDetail` | Màn hình `/courses/[slug]`: thông tin, giá, danh sách bài học, Instructor, nút mua hoặc "Vào học". | trang sản phẩm, trang khóa học | Khóa học, Bài học xem thử |
| Trang học | `LearningPage` | Màn hình Học viên xem video và danh sách bài học của một khóa. | player, classroom | Enrollment, Video |
| Lịch sử đơn | `OrderHistory` | Màn hình Học viên xem các đơn của mình kèm trạng thái. | đơn đã mua, hóa đơn của tôi | Đơn |
| Mã đơn | `OrderCode` | Mã hiển thị để nhận diện một đơn cho Học viên và Admin. | số đơn, order id | Đơn |
| Giá cuối | `FinalPrice` | Giá sau khi áp Coupon, hiển thị ở Giỏ hàng và Đơn. | giá sau giảm, thành tiền | Giỏ hàng, Coupon |
| Vào học | `GoToLearning` | Nút thay cho nút mua khi Học viên đã có Enrollment của khóa. | học ngay, xem khóa học | Enrollment, Chi tiết khóa học |
| Xem thử | `PreviewBadge` | Nhãn trên bài học được đánh dấu Bài học xem thử. | miễn phí, free, demo | Bài học xem thử |
| Thêm vào giỏ | `AddToCart` | Nút thêm khóa học vào Giỏ hàng. | mua ngay, thêm giỏ | Giỏ hàng |
| Gửi duyệt | `SubmitForApproval` | Nút Instructor đưa khóa từ Chưa đăng sang Chờ duyệt (khóa học). Khác "Gửi lại" (chỉ cho khóa Bị từ chối). | nộp duyệt, publish, đăng khóa | Chờ duyệt (khóa học), Gửi lại |
| Gửi báo lỗi | `SendVideoErrorReport` | Nút Học viên gửi Báo lỗi video khi video ở trạng thái Lỗi. | báo cáo, khiếu nại | Báo lỗi video |
| Tạo phiếu chi | `CreatePayout` | Nút Admin tạo Phiếu chi cho Instructor. | thanh toán cho Instructor, chuyển tiền, rút tiền | Phiếu chi, Số dư |
| Đăng nhập bằng Google | `SignInWithGoogle` | Nút đăng nhập của Học viên và Instructor. | đăng nhập Gmail, đăng ký | Học viên, Instructor |
| Đăng nhập bằng email | `SignInWithEmail` | Nút Admin bấm trên màn hình đăng nhập của App quản trị để sang trang đăng nhập email + mật khẩu. | đăng nhập thường, đăng nhập Admin | Admin, Đăng nhập bằng Google |
| Menu tài khoản | `AccountMenu` | Menu ở cuối sidebar App quản trị chứa Đổi mật khẩu (chỉ Admin) và Đăng xuất. | menu người dùng, profile menu | Đổi mật khẩu, Đăng xuất |
| Đổi mật khẩu | `ChangePassword` | Màn hình và thao tác Admin đổi mật khẩu của mình; xong thì mọi token cũ bị thu hồi và phải đăng nhập lại. | đặt lại mật khẩu, quên mật khẩu | Admin, Menu tài khoản |
| Đăng xuất | `SignOut` | Thao tác kết thúc phiên và thu hồi token của người dùng đang đăng nhập. | thoát, logout | Menu tài khoản |
