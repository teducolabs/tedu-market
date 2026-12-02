using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Order.Queries.ListOrderHistory;
using TeduMarket.Application.Tests.Course;
using TeduMarket.Application.Tests.Instructor;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Tests.Order;

[Trait("Category", "Unit")]
public sealed class ListOrderHistoryQueryHandlerTests
{
    private readonly Guid _studentId = Guid.NewGuid();
    private readonly FakeOrderReader _reader = new();

    [Fact]
    public async Task Handle_Student_ListsOnlyOwnOrdersWithRequestedPageAsync()
    {
        // Arrange
        var handler = new ListOrderHistoryQueryHandler(new FakeCurrentUser(RoleNames.Student, _studentId), _reader);

        // Act
        var result = await handler.Handle(new ListOrderHistoryQuery(3, 10), CancellationToken.None);

        // Assert
        Assert.Equal((_studentId, 3, 10), Assert.Single(_reader.OwnedListCalls));
        Assert.Equal(3, result.PageNumber);
    }

    [Theory]
    [InlineData(RoleNames.Admin)]
    [InlineData(RoleNames.Instructor)]
    public async Task Handle_NotStudent_ThrowsForbiddenWithoutReadingAsync(string role)
    {
        // Arrange
        var handler = new ListOrderHistoryQueryHandler(new FakeCurrentUser(role), _reader);

        // Act
        var act = async () => await handler.Handle(new ListOrderHistoryQuery(), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(act);
        Assert.Empty(_reader.OwnedListCalls);
    }
}
