namespace TeduMarket.Application.Video;

/// <param name="VideoId">Id Video.</param>
/// <param name="LessonId">Id Bài học sở hữu Video.</param>
/// <param name="VideoProcessingStatus">Trạng thái xử lý: <c>Processing</c>, <c>Ready</c> hoặc <c>Failed</c>.</param>
/// <param name="SizeBytes">Dung lượng file mp4 đã nhận, tính bằng byte.</param>
public sealed record VideoDto(Guid VideoId, Guid LessonId, string VideoProcessingStatus, long SizeBytes);
