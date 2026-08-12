using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Features.Lessons.Commands.CreateLesson;
using MonsaEdu.Application.Features.Lessons.Commands.UpdateLesson;
using MonsaEdu.Application.Tests.Common;
using MonsaEdu.Domain.Entities;
using Xunit;

namespace MonsaEdu.Application.Tests.AiFeatures;

// بند 4 (الأداء) في وثيقة المتطلبات - البث التكيفي. بنتأكد هنا بس إن الجدولة بتحصل في الوقت
// الصح (وميحصلش تكرار غير ضروري) - التحويل الفعلي نفسه متغطي في TranscodeLessonVideoJobHandlerTests
public class LessonVideoTranscodingSchedulingTests
{
    private const int TeacherId = 20;
    private const int CourseId = 10;

    private static async Task SeedCourseAsync(MonsaEdu.Infrastructure.Persistence.ApplicationDbContext db)
    {
        db.Courses.Add(new Course { Id = CourseId, TeacherId = TeacherId, SubjectId = 30, GradeId = 1, Title = "مادة تجريبية", Price = 0 });
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task CreateLesson_WithVideoUrl_EnqueuesTranscoding()
    {
        using var db = TestDbContextFactory.Create();
        await SeedCourseAsync(db);
        var scheduler = new FakeBackgroundJobScheduler();
        var handler = new CreateLessonCommandHandler(db, scheduler);

        var lessonId = await handler.Handle(
            new CreateLessonCommand(CourseId, TeacherId, "درس جديد", "https://cdn.example.com/video.mp4", null, 0, false),
            CancellationToken.None);

        Assert.Equal(new List<int> { lessonId }, scheduler.EnqueuedLessonIdsForTranscoding);
    }

    [Fact]
    public async Task CreateLesson_WithoutVideoUrl_DoesNotEnqueueTranscoding()
    {
        using var db = TestDbContextFactory.Create();
        await SeedCourseAsync(db);
        var scheduler = new FakeBackgroundJobScheduler();
        var handler = new CreateLessonCommandHandler(db, scheduler);

        await handler.Handle(
            new CreateLessonCommand(CourseId, TeacherId, "درس نصّي بس", null, null, 0, false),
            CancellationToken.None);

        Assert.Empty(scheduler.EnqueuedLessonIdsForTranscoding);
    }

    [Fact]
    public async Task CreateLesson_ByTeacherWhoDoesNotOwnCourse_ThrowsForbiddenAndDoesNotEnqueue()
    {
        using var db = TestDbContextFactory.Create();
        await SeedCourseAsync(db);
        var scheduler = new FakeBackgroundJobScheduler();
        var handler = new CreateLessonCommandHandler(db, scheduler);

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => handler.Handle(
            new CreateLessonCommand(CourseId, TeacherId + 999, "درس جديد", "https://cdn.example.com/video.mp4", null, 0, false),
            CancellationToken.None));

        Assert.Empty(scheduler.EnqueuedLessonIdsForTranscoding);
    }

    [Fact]
    public async Task UpdateLesson_ChangingVideoUrl_EnqueuesTranscoding()
    {
        using var db = TestDbContextFactory.Create();
        await SeedCourseAsync(db);
        var lesson = new Lesson { CourseId = CourseId, Title = "درس", OrderIndex = 0, VideoUrl = "https://cdn.example.com/old.mp4" };
        db.Lessons.Add(lesson);
        await db.SaveChangesAsync();

        var scheduler = new FakeBackgroundJobScheduler();
        var handler = new UpdateLessonCommandHandler(db, scheduler);

        await handler.Handle(
            new UpdateLessonCommand(lesson.Id, TeacherId, "درس", "https://cdn.example.com/new.mp4", null, 0, false),
            CancellationToken.None);

        Assert.Equal(new List<int> { lesson.Id }, scheduler.EnqueuedLessonIdsForTranscoding);
    }

    // تحديث عادي (زي تغيير العنوان بس) من غير ما يلمس الفيديو - منعملش إعادة تحويل من غير داعي
    [Fact]
    public async Task UpdateLesson_KeepingSameVideoUrl_DoesNotReEnqueueTranscoding()
    {
        using var db = TestDbContextFactory.Create();
        await SeedCourseAsync(db);
        var lesson = new Lesson { CourseId = CourseId, Title = "درس قديم", OrderIndex = 0, VideoUrl = "https://cdn.example.com/same.mp4" };
        db.Lessons.Add(lesson);
        await db.SaveChangesAsync();

        var scheduler = new FakeBackgroundJobScheduler();
        var handler = new UpdateLessonCommandHandler(db, scheduler);

        await handler.Handle(
            new UpdateLessonCommand(lesson.Id, TeacherId, "درس بعنوان جديد", "https://cdn.example.com/same.mp4", null, 0, false),
            CancellationToken.None);

        Assert.Empty(scheduler.EnqueuedLessonIdsForTranscoding);
    }

    [Fact]
    public async Task UpdateLesson_RemovingVideoUrl_DoesNotEnqueueTranscoding()
    {
        using var db = TestDbContextFactory.Create();
        await SeedCourseAsync(db);
        var lesson = new Lesson { CourseId = CourseId, Title = "درس", OrderIndex = 0, VideoUrl = "https://cdn.example.com/old.mp4" };
        db.Lessons.Add(lesson);
        await db.SaveChangesAsync();

        var scheduler = new FakeBackgroundJobScheduler();
        var handler = new UpdateLessonCommandHandler(db, scheduler);

        await handler.Handle(
            new UpdateLessonCommand(lesson.Id, TeacherId, "درس", null, null, 0, false),
            CancellationToken.None);

        Assert.Empty(scheduler.EnqueuedLessonIdsForTranscoding);
    }
}
