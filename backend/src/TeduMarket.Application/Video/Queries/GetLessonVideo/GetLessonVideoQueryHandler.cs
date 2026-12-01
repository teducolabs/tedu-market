using Mediator;
using TeduMarket.Application.Common.Exceptions;
using TeduMarket.Application.Course;
using TeduMarket.Application.Identity;
using TeduMarket.Application.Instructor;
using TeduMarket.Domain.Course;

namespace TeduMarket.Application.Video.Queries.GetLessonVideo;

public sealed class GetLessonVideoQueryHandler(
    ICurrentUser currentUser,
    IInstructorProfileReader instructorProfileReader,
    ICourseRepository courseRepository,
    ILessonRepository lessonRepository,
    IVideoReader videoReader)
    : IQueryHandler<GetLessonVideoQuery, VideoDto>
{
    public async ValueTask<VideoDto> Handle(GetLessonVideoQuery query, CancellationToken cancellationToken)
    {
        await LessonAccess.FindCourseForModifyAsync(currentUser, instructorProfileReader, courseRepository, query.CourseId, cancellationToken);
        await LessonAccess.FindLessonOfCourseAsync(lessonRepository, query.CourseId, query.LessonId, cancellationToken);
        return await videoReader.FindByLessonAsync(query.LessonId, cancellationToken)
            ?? throw new NotFoundException("Bài học chưa có Video");
    }
}
