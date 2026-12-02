using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Order.Queries.ListManagedOrders;
using TeduMarket.Application.Tests.Course;
using TeduMarket.Application.Tests.Instructor;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Tests.Order;

[Trait("Category", "Unit")]
public sealed class ListManagedOrdersQueryHandlerTests
{
    private readonly FakeOrderReader _reader = new();

    [Fact]
    public async Task Handle_AdminWithStatus_ListsWithStatusFilterAndPageAsync()
    {
        // Arrange
        var handler = new ListManagedOrdersQueryHandler(new FakeCurrentUser(RoleNames.Admin), _reader);

        // Act
        await handler.Handle(new ListManagedOrdersQuery("OnHold", 2, 50), CancellationToken.None);

        // Assert
        Assert.Equal(("OnHold", 2, 50), Assert.Single(_reader.ManagedListCalls));
    }

    [Fact]
    public async Task Handle_AdminWithBlankStatus_ListsAllStatusesAsync()
    {
        // Arrange
        var handler = new ListManagedOrdersQueryHandler(new FakeCurrentUser(RoleNames.Admin), _reader);

        // Act
        await handler.Handle(new ListManagedOrdersQuery("  "), CancellationToken.None);

        // Assert
        Assert.Null(Assert.Single(_reader.ManagedListCalls).Status);
    }

    [Theory]
    [InlineData(RoleNames.Student)]
    [InlineData(RoleNames.Instructor)]
    public async Task Handle_NotAdmin_ThrowsForbiddenWithoutReadingAsync(string role)
    {
        // Arrange
        var handler = new ListManagedOrdersQueryHandler(new FakeCurrentUser(role), _reader);

        // Act
        var act = async () => await handler.Handle(new ListManagedOrdersQuery(), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(act);
        Assert.Empty(_reader.ManagedListCalls);
    }
}
