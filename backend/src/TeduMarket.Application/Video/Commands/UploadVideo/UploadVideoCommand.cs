using Mediator;

namespace TeduMarket.Application.Video.Commands.UploadVideo;

/// <summary>Admin hoặc Instructor sở hữu khóa tải lên Video mp4 (≤ 1 GB) cho một Bài học; tải lại thì thay Video cũ (FR-35).</summary>
/// <param name="CourseId">Id Khóa học chứa Bài học.</param>
/// <param name="LessonId">Id Bài học nhận Video.</param>
/// <param name="FileName">Tên file người dùng gửi, chỉ để kiểm tra đuôi <c>.mp4</c>; không dùng làm tên file lưu.</param>
/// <param name="ContentLength">Số byte khai báo ở header <c>Content-Length</c>; <c>null</c> khi gửi chunked.</param>
/// <param name="Content">Luồng nội dung file; Handler đọc tối đa 1 GB.</param>
public sealed record UploadVideoCommand(Guid CourseId, Guid LessonId, string? FileName, long? ContentLength, Stream Content) : ICommand<VideoDto>;
