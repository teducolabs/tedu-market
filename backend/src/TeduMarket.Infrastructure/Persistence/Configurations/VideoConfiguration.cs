using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TeduMarket.Domain.Course;
using VideoAggregate = TeduMarket.Domain.Video.Video;

namespace TeduMarket.Infrastructure.Persistence.Configurations;

internal sealed class VideoConfiguration : IEntityTypeConfiguration<VideoAggregate>
{
    public void Configure(EntityTypeBuilder<VideoAggregate> builder)
    {
        builder.ToTable("videos");
        builder.HasKey(video => video.VideoId);
        builder.Property(video => video.VideoId).HasColumnName("video_id").ValueGeneratedNever();
        builder.Property(video => video.LessonId).HasColumnName("lesson_id");
        builder.Property(video => video.SourceFileName).HasColumnName("source_file_name").HasMaxLength(64).IsRequired();
        builder.Property(video => video.SizeBytes).HasColumnName("size_bytes");
        builder.Property(video => video.VideoProcessingStatus).HasColumnName("video_processing_status").HasConversion<string>().HasMaxLength(20);
        builder.Property(video => video.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz");
        builder.Property(video => video.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz");
        builder.HasIndex(video => video.LessonId).IsUnique().HasDatabaseName("ux_videos_lesson_id");
        builder.HasOne<Lesson>().WithMany().HasForeignKey(video => video.LessonId).OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_videos_lessons_lesson_id");
    }
}
