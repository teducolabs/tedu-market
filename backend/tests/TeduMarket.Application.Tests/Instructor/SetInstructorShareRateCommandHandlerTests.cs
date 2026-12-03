using Microsoft.Extensions.Time.Testing;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Instructor.Commands.SetInstructorShareRate;
using TeduMarket.Domain.Identity;
using TeduMarket.Domain.Instructor;

namespace TeduMarket.Application.Tests.Instructor;

[Trait("Category", "Unit")]
public sealed class SetInstructorShareRateCommandHandlerTests
{
    private readonly FakeProfileUnitOfWork _unitOfWork = new();
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 3, 9, 0, 0, TimeSpan.Zero));

    [Fact]
    public async Task Handle_Admin_SetsRateAndReturnsItWithDefaultRateAsync()
    {
        // Arrange
        var profile = InstructorProfile.Create(Guid.NewGuid(), _clock.GetUtcNow());
        var handler = CreateHandler(profile, RoleNames.Admin);

        // Act
        var result = await handler.Handle(new SetInstructorShareRateCommand(profile.InstructorProfileId, 60), CancellationToken.None);

        // Assert
        Assert.Equal(60, profile.InstructorShareRate);
        Assert.Equal(60, result.InstructorShareRate);
        Assert.Equal(70, result.DefaultShareRate);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Theory]
    [InlineData(RoleNames.Instructor)]
    [InlineData(RoleNames.Student)]
    public async Task Handle_NonAdmin_ThrowsForbiddenWithoutChangesAsync(string role)
    {
        // Arrange
        var profile = InstructorProfile.Create(Guid.NewGuid(), _clock.GetUtcNow());
        var handler = CreateHandler(profile, role);

        // Act
        var act = async () => await handler.Handle(new SetInstructorShareRateCommand(profile.InstructorProfileId, 60), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(act);
        Assert.Null(profile.InstructorShareRate);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_ProfileNotFound_ThrowsNotFoundAsync()
    {
        // Arrange
        var handler = CreateHandler(null, RoleNames.Admin);

        // Act
        var act = async () => await handler.Handle(new SetInstructorShareRateCommand(Guid.NewGuid(), 60), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(act);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_MissingRate_ThrowsInvalidOperationAsync()
    {
        // Arrange
        var profile = InstructorProfile.Create(Guid.NewGuid(), _clock.GetUtcNow());
        var handler = CreateHandler(profile, RoleNames.Admin);

        // Act
        var act = async () => await handler.Handle(new SetInstructorShareRateCommand(profile.InstructorProfileId, null), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<InvalidOperationException>(act);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    private SetInstructorShareRateCommandHandler CreateHandler(InstructorProfile? profile, string callerRole) =>
        new(new FakeCurrentUser(callerRole), new FakeProfileRepository(profile), _unitOfWork, new FakeDefaultShareRateProvider(70), _clock);
}
