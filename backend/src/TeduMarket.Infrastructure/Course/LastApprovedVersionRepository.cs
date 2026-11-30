using Microsoft.EntityFrameworkCore;
using TeduMarket.Domain.Course;
using TeduMarket.Infrastructure.Persistence;

namespace TeduMarket.Infrastructure.Course;

internal sealed class LastApprovedVersionRepository(AppDbContext dbContext) : ILastApprovedVersionRepository
{
    public void Add(LastApprovedVersion version) => dbContext.Set<LastApprovedVersion>().Add(version);

    public Task<LastApprovedVersion?> FindByCourseAsync(Guid courseId, CancellationToken cancellationToken) =>
        dbContext.Set<LastApprovedVersion>().SingleOrDefaultAsync(version => version.CourseId == courseId, cancellationToken);
}
