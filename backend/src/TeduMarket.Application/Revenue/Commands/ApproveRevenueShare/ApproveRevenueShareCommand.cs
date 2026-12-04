using Mediator;

namespace TeduMarket.Application.Revenue.Commands.ApproveRevenueShare;

/// <summary>Admin Duyệt Khoản chia chờ duyệt để cộng vào Số dư của Instructor (FR-47).</summary>
public sealed record ApproveRevenueShareCommand(Guid RevenueShareId) : ICommand<RevenueShareApprovalDto>;
