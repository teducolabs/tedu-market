using Mediator;

namespace TeduMarket.Application.Video.Queries.GetLessonVideo;

/// <summary>Admin hoặc Instructor sở hữu khóa xem Video và <c>VideoProcessingStatus</c> của một Bài học; chưa có Video → 404.</summary>
public sealed record GetLessonVideoQuery(Guid CourseId, Guid LessonId) : IQuery<VideoDto>;
