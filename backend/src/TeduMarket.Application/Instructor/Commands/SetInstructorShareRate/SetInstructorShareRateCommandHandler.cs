using Mediator;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Identity;
using TeduMarket.Application.Revenue;
using TeduMarket.Domain.Common;
using TeduMarket.Domain.Identity;
using TeduMarket.Domain.Instructor;

namespace TeduMarket.Application.Instructor.Commands.SetInstructorShareRate;

public sealed class SetInstructorShareRateCommandHandler(
    ICurrentUser currentUser,
    IInstructorProfileRepository instructorProfileRepository,
    IUnitOfWork unitOfWork,
    IDefaultShareRateProvider defaultShareRateProvider,
    TimeProvider timeProvider)
    : ICommandHandler<SetInstructorShareRateCommand, InstructorProfileDto>
{
    public async ValueTask<InstructorProfileDto> Handle(SetInstructorShareRateCommand command, CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(RoleNames.Admin))
        {
            throw new ForbiddenException("Chỉ Admin mới được đặt Tỷ lệ chia riêng");
        }

        var instructorProfile = await instructorProfileRepository.FindAsync(command.InstructorProfileId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy Hồ sơ Instructor");

        instructorProfile.SetShareRate(command.ShareRate ?? throw new InvalidOperationException("ShareRate đã được validator kiểm tra"), timeProvider.GetUtcNow());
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
