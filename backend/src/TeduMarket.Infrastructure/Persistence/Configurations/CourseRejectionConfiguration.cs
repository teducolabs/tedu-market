using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TeduMarket.Domain.Course;
using CourseAggregate = TeduMarket.Domain.Course.Course;

namespace TeduMarket.Infrastructure.Persistence.Configurations;

internal sealed class CourseRejectionConfiguration : IEntityTypeConfiguration<CourseRejection>
{
    public void Configure(EntityTypeBuilder<CourseRejection> builder)
    {
        builder.ToTable("course_rejections");
        builder.HasKey(rejection => rejection.CourseRejectionId);
        builder.Property(rejection => rejection.CourseRejectionId).HasColumnName("course_rejection_id").ValueGeneratedNever();
        builder.Property(rejection => rejection.CourseId).HasColumnName("course_id");
        builder.Property(rejection => rejection.RejectionReason).HasColumnName("rejection_reason").HasMaxLength(CourseAggregate.RejectionReasonMaxLength).IsRequired();
        builder.Property(rejection => rejection.RejectedByUserId).HasColumnName("rejected_by_user_id");
        builder.Property(rejection => rejection.RejectedAt).HasColumnName("rejected_at").HasColumnType("timestamptz");
        builder.HasIndex(rejection => new { rejection.CourseId, rejection.RejectedAt }).HasDatabaseName("ix_course_rejections_course_id_rejected_at");
        builder.HasOne<CourseAggregate>().WithMany().HasForeignKey(rejection => rejection.CourseId).OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_course_rejections_courses_course_id");
    }
}
