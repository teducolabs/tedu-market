using Microsoft.EntityFrameworkCore;
using TeduMarket.Domain.Video;
using TeduMarket.Infrastructure.Persistence;
using VideoAggregate = TeduMarket.Domain.Video.Video;

namespace TeduMarket.Infrastructure.Video;

internal sealed class VideoRepository(AppDbContext dbContext) : IVideoRepository
{
    public void Add(VideoAggregate video) => dbContext.Set<VideoAggregate>().Add(video);

    public Task<VideoAggregate?> FindByLessonAsync(Guid lessonId, CancellationToken cancellationToken) =>
        dbContext.Set<VideoAggregate>().SingleOrDefaultAsync(video => video.LessonId == lessonId, cancellationToken);
}
