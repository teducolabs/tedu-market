using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Revenue;
using TeduMarket.Application.Revenue.Queries.GetRevenueDashboard;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Tests.Revenue;

[Trait("Category", "Unit")]
public sealed class GetRevenueDashboardQueryTests
{
    private static readonly DateTimeOffset _from = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

    private static InstructorRevenueDto Row(decimal revenue) => new(Guid.NewGuid(), "Lan", revenue, 1, revenue / 2, 0);

    [Fact]
    public async Task Handle_Admin_ReadsAllInstructorsAndSumsRevenueAsync()
    {
        // Arrange
        var reader = new FakeRevenueReader();
        reader.Items.Add(Row(100_000));
        reader.Items.Add(Row(50_000));
        var handler = new GetRevenueDashboardQueryHandler(new ShareUser(RoleNames.Admin), reader);

        // Act
        var dashboard = await handler.Handle(new GetRevenueDashboardQuery(_from, _from.AddDays(7)), CancellationToken.None);

        // Assert
        Assert.Equal(150_000, dashboard.TotalRevenue);
        Assert.Equal(2, dashboard.Items.Count);
        Assert.Null(reader.LastInstructorUserId);
        Assert.Equal(_from, reader.LastFrom);
        Assert.Equal(_from.AddDays(7), reader.LastTo);
    }

    [Fact]
    public async Task Handle_Instructor_ReadsOnlyOwnDataAsync()
    {
        // Arrange
        var reader = new FakeRevenueReader();
        var user = new ShareUser(RoleNames.Instructor);
        var handler = new GetRevenueDashboardQueryHandler(user, reader);

        // Act
        await handler.Handle(new GetRevenueDashboardQuery(null, null), CancellationToken.None);

        // Assert
        Assert.Equal(user.UserId, reader.LastInstructorUserId);
    }

    [Theory]
    [InlineData(RoleNames.Student)]
    [InlineData(null)]
    public async Task Handle_NotAdminOrInstructor_ThrowsForbiddenAsync(string? role)
    {
        // Arrange
        var reader = new FakeRevenueReader();
        var handler = new GetRevenueDashboardQueryHandler(new ShareUser(role), reader);

        // Act / Assert
        await Assert.ThrowsAsync<ForbiddenException>(async () => await handler.Handle(new GetRevenueDashboardQuery(null, null), CancellationToken.None));
        Assert.Equal(0, reader.Calls);
    }

    [Fact]
    public void Validate_ToNotAfterFrom_IsInvalid()
    {
        // Act
        var result = new GetRevenueDashboardQueryValidator().Validate(new GetRevenueDashboardQuery(_from, _from));

        // Assert
        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void Validate_OrderedOrOpenRange_IsValid(bool hasFrom, bool hasTo)
    {
        // Act
        var result = new GetRevenueDashboardQueryValidator().Validate(
            new GetRevenueDashboardQuery(hasFrom ? _from : null, hasTo ? _from.AddDays(1) : null));

        // Assert
        Assert.True(result.IsValid);
    }
}
