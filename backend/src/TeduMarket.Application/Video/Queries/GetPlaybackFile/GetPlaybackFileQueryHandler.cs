using Mediator;
using TeduMarket.Application.Common.Exceptions;

namespace TeduMarket.Application.Video.Queries.GetPlaybackFile;

public sealed class GetPlaybackFileQueryHandler(IPlaybackTokenService tokenService, IPlaybackFileLocator fileLocator)
    : IQueryHandler<GetPlaybackFileQuery, PlaybackFileDto>
{
    public ValueTask<PlaybackFileDto> Handle(GetPlaybackFileQuery query, CancellationToken cancellationToken)
    {
        // Chỉ kiểm tra chữ ký và hạn của token, không truy vấn DB để mỗi segment phục vụ nhanh (NFR-20).
        var encodedDirectoryName = tokenService.ReadEncodedDirectoryName(query.Token)
            ?? throw new ForbiddenException("Token phát không hợp lệ hoặc đã hết hạn");
        var contentType = PlaybackFileRules.FindContentType(query.FileName)
            ?? throw new NotFoundException("Không tìm thấy file Video");
        var location = fileLocator.Locate(encodedDirectoryName, query.FileName)
            ?? throw new NotFoundException("Không tìm thấy file Video");
        return ValueTask.FromResult(new PlaybackFileDto(
            location.PhysicalPath, location.AccelRedirectPath, contentType, PlaybackFileRules.IsKey(query.FileName)));
    }
}
