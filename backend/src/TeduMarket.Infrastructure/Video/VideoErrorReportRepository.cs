using TeduMarket.Domain.Video;
using TeduMarket.Infrastructure.Persistence;

namespace TeduMarket.Infrastructure.Video;

internal sealed class VideoErrorReportRepository(AppDbContext dbContext) : IVideoErrorReportRepository
{
    public void Add(VideoErrorReport report) => dbContext.Set<VideoErrorReport>().Add(report);
}
