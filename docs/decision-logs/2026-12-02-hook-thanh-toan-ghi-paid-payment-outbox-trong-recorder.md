---
date: 2026-12-02
status: Proposed
decided_on:
reconstructed: false
supersedes: []
superseded_by:
related: [FR-12, NFR-04, NFR-05, NFR-07, NFR-10, 2026-11-11-chong-paid-hai-lan-bang-cap-nhat-co-dieu-kien.md, 2026-11-11-hook-phan-hoi-200-400-500.md]
cards: [T47]
---
# Hook thanh toán: cổng IOrderPaidRecorder, body lỗi riêng và phạm vi T47

## Bối cảnh
T47 phải đổi Đơn sang Đã thanh toán bằng UPDATE có điều kiện và ghi `Payment` cùng `OutboxMessage` trong một transaction. `IUnitOfWork` chỉ có `SaveChangesAsync`; `ExecuteUpdateAsync` không nằm trong transaction của `SaveChanges`. Payload Hook, mã giao dịch và route chưa được PRD định nghĩa.

## Các lựa chọn đã xem xét
- Thêm `ExecuteInTransactionAsync` vào `IUnitOfWork`: đổi contract của mọi fake và handler hiện có, chỉ để phục vụ một chỗ.
- Handler tự mở transaction qua DbContext: Application phụ thuộc EF Core, sai chiều layer.
- Cổng riêng `IOrderPaidRecorder` (Application) do Infrastructure hiện thực: một transaction chứa UPDATE có điều kiện, `Payment`, `OutboxMessage`. Được chọn.
- Body lỗi Hook: ProblemDetails (đã dùng chỗ khác) hay `{errorCode, errorMessage}` theo log 2026-11-11: chọn `{errorCode, errorMessage}`; `GlobalExceptionHandler` bắt riêng đường dẫn Hook để lỗi không lường cũng ra 500 `INTERNAL_ERROR` đúng dạng.

## Quyết định
`IOrderPaidRecorder.TryRecordPaidAsync` làm cả ba việc trong một transaction và trả `false` khi không dòng nào đổi (đã có bên khác `Paid`/đổi trạng thái) mà không ghi gì. Route `POST /api/v1/payments/hook` (theo `docs/deploy.md`), token cấu hình `PaymentHook:ApiToken`, body `{transferContent, amount, transactionReference?}`, rate limit 60 request/phút/IP. T47 chỉ xử lý đường thành công; sai số tiền, Đơn Hết hạn/Đã hủy/Mới quá hạn chỉ bị từ chối (400, không ghi gì) cho tới khi T49 ghi `Payment`/`AmountDiscrepancy` và chuyển `OnHold`.

## Lý do
Giữ Application không biết EF, không đổi `IUnitOfWork`; UPDATE có điều kiện + cùng transaction thỏa NFR-04, NFR-05. Phạm vi T47/T49 theo mô tả hai thẻ.

## Đánh đổi / hệ quả
Logic điều kiện Paid nằm ở câu LINQ/SQL của recorder và lặp lại `Order.CanReceivePaymentAt` ở handler (kiểm trước để trả lỗi sớm). Tên trường `transactionReference` thay `transactionRef` trong architecture (không viết tắt). Hook chưa có đối tác thật, payload có thể phải đổi khi tích hợp. Giới hạn 60/phút/IP là con số tạm do agent chọn. Trước khi T49 xong, tiền về cho Đơn quá hạn/sai số tiền không được ghi lại.

## Bằng chứng
Agent chọn tạm khi làm T47; chủ dự án chưa xác nhận.
