using Mediator;

namespace TeduMarket.Application.Instructor.Commands.SetInstructorShareRate;

/// <summary>Admin đặt Tỷ lệ chia riêng (%) cho một Instructor (FR-39).</summary>
public sealed record SetInstructorShareRateCommand(Guid InstructorProfileId, int? ShareRate) : ICommand<InstructorProfileDto>;
