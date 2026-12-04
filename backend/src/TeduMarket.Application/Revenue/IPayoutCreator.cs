using TeduMarket.Domain.Revenue;

namespace TeduMarket.Application.Revenue;

/// <summary>Kết quả thử Tạo phiếu chi.</summary>
public enum PayoutCreationOutcome
{
    Created,
    InstructorNotFound,
    ExceedsBalance,
}

/// <summary>
/// Ghi Phiếu chi chỉ khi số tiền không vượt Số dư (FR-48). Khóa dòng Hồ sơ Instructor trong transaction rồi kiểm tra Số dư và ghi,
/// nên hai Phiếu chi cùng lúc của một Instructor không cùng vượt Số dư (NFR-04).
/// </summary>
public interface IPayoutCreator
{
    Task<PayoutCreationOutcome> TryCreateAsync(Payout payout, CancellationToken cancellationToken);
}
