using Mediator;

namespace TeduMarket.Application.Revenue.Queries.GetRevenueDashboard;

/// <summary>Admin xem mọi Instructor, Instructor chỉ xem của mình (FR-25); <c>From</c> tính, <c>To</c> không tính; bỏ trống là không giới hạn.</summary>
public sealed record GetRevenueDashboardQuery(DateTimeOffset? From, DateTimeOffset? To) : IQuery<RevenueDashboardDto>;
