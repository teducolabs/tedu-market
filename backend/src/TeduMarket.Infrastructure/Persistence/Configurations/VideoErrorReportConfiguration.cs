using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TeduMarket.Domain.Course;
using TeduMarket.Domain.Video;
using TeduMarket.Infrastructure.Identity;

namespace TeduMarket.Infrastructure.Persistence.Configurations;

internal sealed class VideoErrorReportConfiguration : IEntityTypeConfiguration<VideoErrorReport>
{
    public void Configure(EntityTypeBuilder<VideoErrorReport> builder)
    {
        builder.ToTable("video_error_reports");
        builder.HasKey(report => report.VideoErrorReportId);
        builder.Property(report => report.VideoErrorReportId).HasColumnName("video_error_report_id").ValueGeneratedNever();
        builder.Property(report => report.StudentId).HasColumnName("student_id");
        builder.Property(report => report.LessonId).HasColumnName("lesson_id");
        builder.Property(report => report.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz");
        builder.HasIndex(report => new { report.StudentId, report.LessonId }).IsUnique().HasDatabaseName("ux_video_error_reports_student_id_lesson_id");
        builder.HasIndex(report => report.LessonId).HasDatabaseName("ix_video_error_reports_lesson_id");
        builder.HasOne<User>().WithMany().HasForeignKey(report => report.StudentId).OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_video_error_reports_users_student_id");
        builder.HasOne<Lesson>().WithMany().HasForeignKey(report => report.LessonId).OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_video_error_reports_lessons_lesson_id");
    }
}
