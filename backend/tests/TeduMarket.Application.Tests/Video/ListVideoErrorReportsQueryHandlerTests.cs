using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Identity;
using TeduMarket.Application.Video.Queries.ListVideoErrorReports;
using TeduMarket.Domain.Identity;

namespace TeduMarket.Application.Tests.Video;

[Trait("Category", "Unit")]
public sealed class ListVideoErrorReportsQueryHandlerTests
{
    private readonly FakeVideoErrorReportReader _reader = new(new FakeVideoErrorReportRepository());

    [Fact]
    public async Task Handle_Admin_ReturnsReportsFromReaderAsync()
    {
        // Arrange
        _reader.Existing.Add(Domain.Video.VideoErrorReport.Create(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UnixEpoch));
        var handler = new ListVideoErrorReportsQueryHandler(new ListUser(RoleNames.Admin), _reader);

        // Act
        var result = await handler.Handle(new ListVideoErrorReportsQuery(2, 10), CancellationToken.None);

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
        var handler = new ListVideoErrorReportsQueryHandler(new ListUser(role), _reader);

        // Act / Assert
        await Assert.ThrowsAsync<ForbiddenException>(async () => await handler.Handle(new ListVideoErrorReportsQuery(), CancellationToken.None));
        Assert.Equal(0, _reader.ListCalls);
    }

    private sealed class ListUser(string? role) : ICurrentUser
    {
        public Guid? UserId { get; } = Guid.NewGuid();

        public bool IsInRole(string roleName) => role is not null && roleName == role;
    }
}
