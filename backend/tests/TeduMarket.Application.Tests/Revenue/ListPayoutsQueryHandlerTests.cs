using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Revenue;
using TeduMarket.Application.Revenue.Queries.ListInstructorBalances;
using TeduMarket.Application.Revenue.Queries.ListPayouts;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Tests.Revenue;

[Trait("Category", "Unit")]
public sealed class ListPayoutsQueryHandlerTests
{
    [Fact]
    public async Task Handle_Admin_ReturnsPayoutsFromReaderAsync()
    {
        // Arrange
        var reader = new FakePayoutReader();
        reader.Payouts.Add(new PayoutDto(Guid.NewGuid(), Guid.NewGuid(), "Lan", 1_000, Guid.NewGuid(), DateTimeOffset.UnixEpoch));
        var handler = new ListPayoutsQueryHandler(new ShareUser(RoleNames.Admin), reader);

        // Act
        var page = await handler.Handle(new ListPayoutsQuery(), CancellationToken.None);

        // Assert
        Assert.Single(page.Items);
    }

    [Theory]
    [InlineData(RoleNames.Student)]
    [InlineData(RoleNames.Instructor)]
    [InlineData(null)]
    public async Task Handle_NotAdmin_ThrowsForbiddenAsync(string? role)
    {
        // Arrange
        var reader = new FakePayoutReader();
        var handler = new ListPayoutsQueryHandler(new ShareUser(role), reader);

        // Act / Assert
        await Assert.ThrowsAsync<ForbiddenException>(async () => await handler.Handle(new ListPayoutsQuery(), CancellationToken.None));
        Assert.Equal(0, reader.ListCalls);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public void Validate_BadPaging_IsInvalid(int pageNumber, int pageSize)
    {
        // Act
        var result = new ListPayoutsQueryValidator().Validate(new ListPayoutsQuery(pageNumber, pageSize));

        // Assert
        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task HandleBalances_Admin_ReturnsBalancesFromReaderAsync()
    {
        // Arrange
        var reader = new FakeRevenueShareReader();
        reader.Balances.Add(new InstructorBalanceDto(Guid.NewGuid(), "Lan", 1_200_000));
        var handler = new ListInstructorBalancesQueryHandler(new ShareUser(RoleNames.Admin), reader);

        // Act
        var balances = await handler.Handle(new ListInstructorBalancesQuery(), CancellationToken.None);

        // Assert
        Assert.Equal(1_200_000, Assert.Single(balances).Balance);
    }

    [Theory]
    [InlineData(RoleNames.Student)]
    [InlineData(RoleNames.Instructor)]
    public async Task HandleBalances_NotAdmin_ThrowsForbiddenAsync(string role)
    {
        // Arrange
        var reader = new FakeRevenueShareReader();
        var handler = new ListInstructorBalancesQueryHandler(new ShareUser(role), reader);

        // Act / Assert
        await Assert.ThrowsAsync<ForbiddenException>(async () => await handler.Handle(new ListInstructorBalancesQuery(), CancellationToken.None));
        Assert.Equal(0, reader.ListBalancesCalls);
    }
}
