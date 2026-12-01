using TeduMarket.Application.Enrollment;

namespace TeduMarket.Application.Tests.Enrollment;

internal sealed class FakeEnrollmentReader(IReadOnlyList<MyCourseDto>? myCourses = null) : IEnrollmentReader
{
    public HashSet<Guid> CoursesWithEnrollment { get; } = [];

    public Guid? ListedStudentId { get; private set; }

    public Task<bool> ExistsAsync(Guid studentId, Guid courseId, CancellationToken cancellationToken) =>
        Task.FromResult(CoursesWithEnrollment.Contains(courseId));

    public Task<bool> HasAnyForCourseAsync(Guid courseId, CancellationToken cancellationToken) =>
        Task.FromResult(CoursesWithEnrollment.Contains(courseId));

    public Task<IReadOnlyList<MyCourseDto>> ListMyCoursesAsync(Guid studentId, CancellationToken cancellationToken)
    {
        ListedStudentId = studentId;
        return Task.FromResult(myCourses ?? []);
    }
}
