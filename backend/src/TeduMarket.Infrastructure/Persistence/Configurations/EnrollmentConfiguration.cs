using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TeduMarket.Infrastructure.Identity;
using CourseAggregate = TeduMarket.Domain.Course.Course;
using EnrollmentAggregate = TeduMarket.Domain.Enrollment.Enrollment;

namespace TeduMarket.Infrastructure.Persistence.Configurations;

internal sealed class EnrollmentConfiguration : IEntityTypeConfiguration<EnrollmentAggregate>
{
    public void Configure(EntityTypeBuilder<EnrollmentAggregate> builder)
    {
        builder.ToTable("enrollments");
        builder.HasKey(enrollment => enrollment.EnrollmentId);
        builder.Property(enrollment => enrollment.EnrollmentId).HasColumnName("enrollment_id").ValueGeneratedNever();
        builder.Property(enrollment => enrollment.StudentId).HasColumnName("student_id");
        builder.Property(enrollment => enrollment.CourseId).HasColumnName("course_id");
        builder.Property(enrollment => enrollment.EnrolledAt).HasColumnName("enrolled_at").HasColumnType("timestamptz");
        builder.HasIndex(enrollment => new { enrollment.StudentId, enrollment.CourseId }).IsUnique().HasDatabaseName("ux_enrollments_student_id_course_id");
        builder.HasIndex(enrollment => enrollment.CourseId).HasDatabaseName("ix_enrollments_course_id");
        builder.HasOne<User>().WithMany().HasForeignKey(enrollment => enrollment.StudentId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_enrollments_users_student_id");
        builder.HasOne<CourseAggregate>().WithMany().HasForeignKey(enrollment => enrollment.CourseId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_enrollments_courses_course_id");
    }
}
