namespace TeduMarket.Domain.Enrollment;

/// <summary>Quyền học một Khóa học của một Học viên; mỗi cặp (Học viên, Khóa học) chỉ có một Enrollment (FR-14, FR-15, NFR-04).</summary>
public sealed class Enrollment
{
    private Enrollment()
    {
    }

    public Guid EnrollmentId { get; private set; }

    /// <summary>Id người dùng của Học viên được học; không đổi sau khi tạo.</summary>
    public Guid StudentId { get; private set; }

    /// <summary>Id Khóa học được học; không đổi sau khi tạo.</summary>
    public Guid CourseId { get; private set; }

    public DateTimeOffset EnrolledAt { get; private set; }

    public static Enrollment Create(Guid studentId, Guid courseId, DateTimeOffset enrolledAt)
    {
        if (studentId == Guid.Empty)
        {
            throw new Common.DomainException("INVALID_ENROLLMENT", "Enrollment phải thuộc một Học viên");
        }

        if (courseId == Guid.Empty)
        {
            throw new Common.DomainException("INVALID_ENROLLMENT", "Enrollment phải thuộc một Khóa học");
        }

        return new Enrollment
        {
            EnrollmentId = Guid.CreateVersion7(),
            StudentId = studentId,
            CourseId = courseId,
            EnrolledAt = enrolledAt,
        };
    }
}
