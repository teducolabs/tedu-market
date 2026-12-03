using Mediator;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Identity;
using TeduMarket.Application.Revenue;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Identity;
using TeduMarket.Domain.Instructor;

namespace TeduMarket.Application.Instructor.Commands.ClearInstructorShareRate;

public sealed class ClearInstructorShareRateCommandHandler(
    ICurrentUser currentUser,
    IInstructorProfileRepository instructorProfileRepository,
    IUnitOfWork unitOfWork,
    IDefaultShareRateProvider defaultShareRateProvider,
    TimeProvider timeProvider)
    : ICommandHandler<ClearInstructorShareRateCommand, InstructorProfileDto>
{
    public async ValueTask<InstructorProfileDto> Handle(ClearInstructorShareRateCommand command, CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(RoleNames.Admin))
        {
            throw new ForbiddenException("Chỉ Admin mới được xóa Tỷ lệ chia riêng");
        }

        var instructorProfile = await instructorProfileRepository.FindAsync(command.InstructorProfileId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy Hồ sơ Instructor");

        instructorProfile.ClearShareRate(timeProvider.GetUtcNow());
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new InstructorProfileDto(
            instructorProfile.InstructorProfileId,
            instructorProfile.UserId,
            instructorProfile.DisplayName,
            instructorProfile.Biography,
            instructorProfile.AvatarUrl,
            instructorProfile.InstructorShareRate,
            defaultShareRateProvider.DefaultShareRate);
    }
}
