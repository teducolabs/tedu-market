using TeduMarket.Domain.Enrollment;
using TeduMarket.Infrastructure.Persistence;
using EnrollmentAggregate = TeduMarket.Domain.Enrollment.Enrollment;

namespace TeduMarket.Infrastructure.Enrollment;

internal sealed class EnrollmentRepository(AppDbContext dbContext) : IEnrollmentRepository
{
    public void Add(EnrollmentAggregate enrollment) => dbContext.Set<EnrollmentAggregate>().Add(enrollment);
}
