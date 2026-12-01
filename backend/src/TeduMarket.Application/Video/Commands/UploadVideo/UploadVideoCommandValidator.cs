using FluentValidation;

namespace TeduMarket.Application.Video.Commands.UploadVideo;

public sealed class UploadVideoCommandValidator : AbstractValidator<UploadVideoCommand>
{
    public UploadVideoCommandValidator()
    {
        RuleFor(command => command.CourseId).NotEmpty().WithMessage("Cần chọn Khóa học");
        RuleFor(command => command.LessonId).NotEmpty().WithMessage("Cần chọn Bài học");
        RuleFor(command => command.FileName)
            .Must(VideoRules.HasMp4Extension).WithMessage("Chỉ nhận file mp4");
        RuleFor(command => command.ContentLength)
            .Must(length => length is null or > 0).WithMessage("File Video không được rỗng")
            .Must(length => length is null or <= VideoRules.MaxSizeBytes).WithMessage("Video tối đa 1 GB");
    }
}
