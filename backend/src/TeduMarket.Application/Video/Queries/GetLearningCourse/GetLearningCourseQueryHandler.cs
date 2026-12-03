using Mediator;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Enrollment;
using TeduMarket.Application.Identity;
using TeduMarket.Domain.Course;
using TeduMarket.Domain.Video;

namespace TeduMarket.Application.Video.Queries.GetLearningCourse;

public sealed class GetLearningCourseQueryHandler(
    ICurrentUser currentUser,
    ICourseRepository courseRepository,
    ILastApprovedVersionRepository lastApprovedVersionRepository,
    IEnrollmentReader enrollmentReader,
    IVideoReader videoReader,
    IVideoErrorReportReader reportReader)
    : IQueryHandler<GetLearningCourseQuery, LearningCourseDto>
{
    public async ValueTask<LearningCourseDto> Handle(GetLearningCourseQuery query, CancellationToken cancellationToken)
    {
        var course = await courseRepository.FindAsync(query.CourseId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy Khóa học");
        var version = await lastApprovedVersionRepository.FindByCourseAsync(query.CourseId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy Khóa học");

        var hasEnrollment = currentUser.UserId is { } studentId
            && await enrollmentReader.ExistsAsync(studentId, query.CourseId, cancellationToken);
        if (!hasEnrollment && course.Status != CourseStatus.Published)
        {
            throw new NotFoundException("Không tìm thấy Khóa học");
        }

        var snapshot = version.ReadSnapshot();
        var statuses = await videoReader.ListStatusesByLessonsAsync([.. snapshot.Lessons.Select(lesson => lesson.LessonId)], cancellationToken);
        var lessons = new List<LearningLessonDto>();
        foreach (var lesson in snapshot.Lessons.OrderBy(item => item.LessonOrder))
        {
            var status = statuses.GetValueOrDefault(lesson.LessonId);
            // Chỉ Học viên có Enrollment gửi được Báo lỗi video, và chỉ khi Video lỗi: bỏ qua truy vấn ở các trường hợp còn lại.
            var hasReported = hasEnrollment
                && status == nameof(VideoProcessingStatus.Failed)
                && currentUser.UserId is { } userId
                && await reportReader.ExistsAsync(userId, lesson.LessonId, cancellationToken);
            lessons.Add(new LearningLessonDto(lesson.LessonId, lesson.LessonTitle, lesson.LessonOrder, lesson.IsPreview, status, hasReported));
        }

        return new LearningCourseDto(course.CourseId, snapshot.Title, snapshot.Slug, hasEnrollment, lessons);
    }
}
