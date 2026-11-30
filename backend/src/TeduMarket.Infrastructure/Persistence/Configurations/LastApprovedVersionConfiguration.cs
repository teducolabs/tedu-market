using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TeduMarket.Domain.Course;
using CourseAggregate = TeduMarket.Domain.Course.Course;

namespace TeduMarket.Infrastructure.Persistence.Configurations;

internal sealed class LastApprovedVersionConfiguration : IEntityTypeConfiguration<LastApprovedVersion>
{
    public void Configure(EntityTypeBuilder<LastApprovedVersion> builder)
    {
        builder.ToTable("last_approved_versions");
        builder.HasKey(version => version.CourseId);
        builder.Property(version => version.CourseId).HasColumnName("course_id").ValueGeneratedNever();
        builder.Property(version => version.Snapshot).HasColumnName("snapshot").HasColumnType("jsonb").IsRequired();
        builder.Property(version => version.ApprovedAt).HasColumnName("approved_at").HasColumnType("timestamptz");
        builder.HasOne<CourseAggregate>().WithOne().HasForeignKey<LastApprovedVersion>(version => version.CourseId).OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_last_approved_versions_courses_course_id");
    }
}
