using Mediator;

namespace TeduMarket.Application.Revenue.Commands.CreatePayout;

/// <summary>Admin Tạo phiếu chi cho một Instructor; số tiền không vượt Số dư (FR-48).</summary>
public sealed record CreatePayoutCommand(Guid InstructorProfileId, decimal? Amount) : ICommand<PayoutCreationDto>;
