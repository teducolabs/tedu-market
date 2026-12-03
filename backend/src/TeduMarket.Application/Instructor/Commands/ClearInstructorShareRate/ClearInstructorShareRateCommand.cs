using Mediator;

namespace TeduMarket.Application.Instructor.Commands.ClearInstructorShareRate;

/// <summary>Admin xóa Tỷ lệ chia riêng của một Instructor để quay về Tỷ lệ chia chung (FR-39).</summary>
public sealed record ClearInstructorShareRateCommand(Guid InstructorProfileId) : ICommand<InstructorProfileDto>;
