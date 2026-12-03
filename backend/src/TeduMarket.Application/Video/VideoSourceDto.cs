namespace TeduMarket.Application.Video;

/// <param name="VideoProcessingStatus">Trạng thái xử lý: <c>Processing</c>, <c>Ready</c> hoặc <c>Failed</c>.</param>
/// <param name="SourceFileName">Tên file gốc do hệ thống sinh; suy ra thư mục HLS.</param>
public sealed record VideoSourceDto(string VideoProcessingStatus, string SourceFileName);
