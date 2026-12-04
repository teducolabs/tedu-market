using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Revenue;
using TeduMarket.Application.Revenue.Queries.ListPendingShares;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Tests.Revenue;

[Trait("Category", "Unit")]
public sealed class ListPendingSharesQueryHandlerTests
{
    private readonly FakeRevenueShareReader _reader = new();

    [Fact]
    public async Task Handle_Admin_ReturnsPendingSharesFromReaderAsync()
    {
        // Arrange
        _reader.Pending.Add(new PendingShareDto(Guid.NewGuid(), "TM123", Guid.NewGuid(), "Khóa 1", Guid.NewGuid(), "Lan", 70_000, 70, DateTimeOffset.UnixEpoch));
        var handler = new ListPendingSharesQueryHandler(new ShareUser(RoleNames.Admin), _reader);

        // Act
        var result = await handler.Handle(new ListPendingSharesQuery(2, 10), CancellationToken.None);

        // Assert
        Assert.Single(result.Items);
        Assert.Equal(2, result.PageNumber);
        Assert.Equal(10, result.PageSize);
    }

    [Theory]
    [InlineData(RoleNames.Student)]
    [InlineData(RoleNames.Instructor)]
    [InlineData(null)]
    public async Task Handle_NotAdmin_ThrowsForbiddenWithoutReadingAsync(string? role)
    {
        // Arrange
        var handler = new ListPendingSharesQueryHandler(new ShareUser(role), _reader);

        // Act / Assert
        await Assert.ThrowsAsync<ForbiddenException>(async () => await handler.Handle(new ListPendingSharesQuery(), CancellationToken.None));
        Assert.Equal(0, _reader.ListCalls);
    }
}
