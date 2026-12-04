using TeduMarket.Domain.Common;

namespace TeduMarket.Domain.Revenue;

/// <summary>Phiếu chi: bản ghi Admin tạo (Instructor, số tiền, thời điểm, người tạo) để kế toán chuyển khoản ngoài hệ thống; trừ vào Số dư (FR-48).</summary>
public sealed class Payout
{
    private Payout()
    {
    }

    public Guid PayoutId { get; private set; }

    /// <summary>Id Hồ sơ Instructor nhận Phiếu chi.</summary>
    public Guid InstructorProfileId { get; private set; }

    /// <summary>Số tiền (đồng): số nguyên dương.</summary>
    public decimal Amount { get; private set; }

    /// <summary>Admin tạo Phiếu chi.</summary>
    public Guid CreatedByUserId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static Payout Create(Guid instructorProfileId, decimal amount, Guid createdByUserId, DateTimeOffset createdAt)
    {
        if (instructorProfileId == Guid.Empty || createdByUserId == Guid.Empty)
        {
            throw new DomainException("INVALID_PAYOUT", "Phiếu chi cần Instructor và người tạo");
        }

        if (amount <= 0 || amount != decimal.Truncate(amount))
        {
            throw new DomainException("INVALID_PAYOUT", "Số tiền Phiếu chi phải là số nguyên dương");
        }

        return new Payout
        {
            PayoutId = Guid.CreateVersion7(),
            InstructorProfileId = instructorProfileId,
            Amount = amount,
            CreatedByUserId = createdByUserId,
            CreatedAt = createdAt,
        };
    }
}
