using Microsoft.Extensions.Time.Testing;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Instructor.Commands.ClearInstructorShareRate;
using TeduMarket.Domain.Identity;
using TeduMarket.Domain.Instructor;

namespace TeduMarket.Application.Tests.Instructor;

[Trait("Category", "Unit")]
public sealed class ClearInstructorShareRateCommandHandlerTests
{
    private readonly FakeProfileUnitOfWork _unitOfWork = new();
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 3, 9, 0, 0, TimeSpan.Zero));

    [Fact]
    public async Task Handle_Admin_ClearsRateAndReturnsDefaultRateAsync()
    {
        // Arrange
        var profile = InstructorProfile.Create(Guid.NewGuid(), _clock.GetUtcNow());
        profile.SetShareRate(60, _clock.GetUtcNow());
        var handler = CreateHandler(profile, RoleNames.Admin);

        // Act
        var result = await handler.Handle(new ClearInstructorShareRateCommand(profile.InstructorProfileId), CancellationToken.None);

        // Assert
        Assert.Null(profile.InstructorShareRate);
        Assert.Null(result.InstructorShareRate);
        Assert.Equal(70, result.DefaultShareRate);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_Instructor_ThrowsForbiddenAndKeepsRateAsync()
    {
        // Arrange
        var profile = InstructorProfile.Create(Guid.NewGuid(), _clock.GetUtcNow());
        profile.SetShareRate(60, _clock.GetUtcNow());
        var handler = CreateHandler(profile, RoleNames.Instructor);

        // Act
        var act = async () => await handler.Handle(new ClearInstructorShareRateCommand(profile.InstructorProfileId), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<ForbiddenException>(act);
        Assert.Equal(60, profile.InstructorShareRate);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_ProfileNotFound_ThrowsNotFoundAsync()
    {
        // Arrange
        var handler = CreateHandler(null, RoleNames.Admin);

        // Act
        var act = async () => await handler.Handle(new ClearInstructorShareRateCommand(Guid.NewGuid()), CancellationToken.None);

        // Assert
        await Assert.ThrowsAsync<NotFoundException>(act);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    private ClearInstructorShareRateCommandHandler CreateHandler(InstructorProfile? profile, string callerRole) =>
        new(new FakeCurrentUser(callerRole), new FakeProfileRepository(profile), _unitOfWork, new FakeDefaultShareRateProvider(70), _clock);
}
