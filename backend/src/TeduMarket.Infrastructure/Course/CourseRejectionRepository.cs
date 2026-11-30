using TeduMarket.Domain.Course;
using TeduMarket.Infrastructure.Persistence;

namespace TeduMarket.Infrastructure.Course;

internal sealed class CourseRejectionRepository(AppDbContext dbContext) : ICourseRejectionRepository
{
    public void Add(CourseRejection rejection) => dbContext.Set<CourseRejection>().Add(rejection);
}
