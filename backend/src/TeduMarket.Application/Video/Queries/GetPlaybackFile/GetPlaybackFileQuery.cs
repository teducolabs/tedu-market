using Mediator;

namespace TeduMarket.Application.Video.Queries.GetPlaybackFile;

/// <summary>Tìm file HLS (playlist, segment, khóa) mà Token phát cho phép đọc; token sai hoặc hết hạn → 403, file không thuộc danh sách → 404.</summary>
public sealed record GetPlaybackFileQuery(string Token, string FileName) : IQuery<PlaybackFileDto>;
