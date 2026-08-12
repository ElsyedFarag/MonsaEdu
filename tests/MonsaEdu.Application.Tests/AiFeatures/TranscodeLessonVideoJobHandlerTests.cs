using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Jobs;
using MonsaEdu.Application.Tests.Common;
using MonsaEdu.Domain.Entities;
using Xunit;

namespace MonsaEdu.Application.Tests.AiFeatures;

// بند 4 (الأداء) في وثيقة المتطلبات - البث التكيفي. راجع الشرح الكامل في TranscodeLessonVideoJob
// نفسها عن سبب تصميم كل حالة من الحالات دي (تجاهل روابط يوتيوب، عدم الكتابة فوق فيديو جديد...)
public class TranscodeLessonVideoJobHandlerTests
{
    private static async Task<Lesson> SeedLessonAsync(
        MonsaEdu.Infrastructure.Persistence.ApplicationDbContext db, string? videoUrl)
    {
        var lesson = new Lesson { CourseId = 10, Title = "درس تجريبي", OrderIndex = 0, VideoUrl = videoUrl };
        db.Lessons.Add(lesson);
        await db.SaveChangesAsync();
        return lesson;
    }

    [Fact]
    public async Task Execute_RawUploadedMp4_TranscodesAndUpdatesLessonVideoUrl()
    {
        using var db = TestDbContextFactory.Create();
        var lesson = await SeedLessonAsync(db, "https://cdn.example.com/uploads/lesson-videos/abc-video.mp4");
        var transcoder = new FakeVideoTranscodingService { MasterPlaylistUrlToReturn = "https://cdn.example.com/hls/lesson-1/master.m3u8" };
        var job = new TranscodeLessonVideoJob(db, transcoder);

        await job.ExecuteAsync(lesson.Id, CancellationToken.None);

        var updated = db.Lessons.Single(l => l.Id == lesson.Id);
        Assert.Equal("https://cdn.example.com/hls/lesson-1/master.m3u8", updated.VideoUrl);
        Assert.Single(transcoder.RequestsReceived);
    }

    [Theory]
    [InlineData("https://www.youtube.com/watch?v=abc123")]
    [InlineData("https://youtu.be/abc123")]
    [InlineData("https://vimeo.com/12345678")]
    public async Task Execute_ExternalEmbedLink_SkipsTranscodingEntirely(string externalUrl)
    {
        using var db = TestDbContextFactory.Create();
        var lesson = await SeedLessonAsync(db, externalUrl);
        var transcoder = new FakeVideoTranscodingService();
        var job = new TranscodeLessonVideoJob(db, transcoder);

        await job.ExecuteAsync(lesson.Id, CancellationToken.None);

        Assert.Empty(transcoder.RequestsReceived);
        Assert.Equal(externalUrl, db.Lessons.Single(l => l.Id == lesson.Id).VideoUrl);
    }

    [Fact]
    public async Task Execute_AlreadyHlsUrl_SkipsReTranscoding()
    {
        using var db = TestDbContextFactory.Create();
        var lesson = await SeedLessonAsync(db, "https://cdn.example.com/hls/lesson-1/master.m3u8");
        var transcoder = new FakeVideoTranscodingService();
        var job = new TranscodeLessonVideoJob(db, transcoder);

        await job.ExecuteAsync(lesson.Id, CancellationToken.None);

        Assert.Empty(transcoder.RequestsReceived);
    }

    [Fact]
    public async Task Execute_ServiceDisabled_DoesNotThrowAndLeavesVideoUrlUnchanged()
    {
        using var db = TestDbContextFactory.Create();
        var lesson = await SeedLessonAsync(db, "https://cdn.example.com/uploads/lesson-videos/abc-video.mp4");
        var transcoder = new FakeVideoTranscodingService { IsEnabled = false };
        var job = new TranscodeLessonVideoJob(db, transcoder);

        await job.ExecuteAsync(lesson.Id, CancellationToken.None);

        Assert.Equal("https://cdn.example.com/uploads/lesson-videos/abc-video.mp4", db.Lessons.Single(l => l.Id == lesson.Id).VideoUrl);
    }

    [Fact]
    public async Task Execute_TranscodingFails_LeavesRawVideoUrlUnchanged()
    {
        using var db = TestDbContextFactory.Create();
        var lesson = await SeedLessonAsync(db, "https://cdn.example.com/uploads/lesson-videos/abc-video.mp4");
        var transcoder = new FakeVideoTranscodingService { MasterPlaylistUrlToReturn = null };
        var job = new TranscodeLessonVideoJob(db, transcoder);

        await job.ExecuteAsync(lesson.Id, CancellationToken.None);

        Assert.Equal("https://cdn.example.com/uploads/lesson-videos/abc-video.mp4", db.Lessons.Single(l => l.Id == lesson.Id).VideoUrl);
    }

    // لو المدرس غيّر الفيديو تاني وهو التحويل القديم لسه شغال (سيناريو نادر بس ممكن، خصوصًا
    // إن التحويل بياخد دقايق) - مينفعش نكتب رابط HLS بتاع الفيديو القديم فوق الفيديو الجديد.
    // بنحاكي السباق فعليًا: خلال استدعاء التحويل نفسه (زي لو كان شغال في الخلفية لدقايق)،
    // "المدرس" بيغيّر رابط فيديو الدرس في قاعدة البيانات قبل ما التحويل يخلص
    [Fact]
    public async Task Execute_VideoUrlChangedWhileTranscoding_DoesNotOverwriteNewerVideo()
    {
        using var db = TestDbContextFactory.Create();
        const string oldVideoUrl = "https://cdn.example.com/uploads/lesson-videos/old-video.mp4";
        const string newVideoUrl = "https://cdn.example.com/uploads/lesson-videos/new-video.mp4";
        var lesson = await SeedLessonAsync(db, oldVideoUrl);

        var transcoder = new RaceSimulatingVideoTranscodingService(db, lesson.Id, newVideoUrl);
        var job = new TranscodeLessonVideoJob(db, transcoder);

        await job.ExecuteAsync(lesson.Id, CancellationToken.None);

        // الرابط الجديد (اللي المدرس "حطه" أثناء التحويل) لازم يفضل زي ما هو - مش رابط HLS
        // بتاع الفيديو القديم اللي كان بيتحوّل وقت ما التغيير حصل
        Assert.Equal(newVideoUrl, db.Lessons.Single(l => l.Id == lesson.Id).VideoUrl);
    }

    // Test double مخصص للسيناريو ده بس - بيحاكي "المدرس غيّر الفيديو أثناء التحويل" عن طريق
    // تعديل قاعدة البيانات جوّه TranscodeToAdaptiveHlsAsync نفسها (بدل انتظار حقيقي)
    private class RaceSimulatingVideoTranscodingService : IVideoTranscodingService
    {
        private readonly MonsaEdu.Infrastructure.Persistence.ApplicationDbContext _db;
        private readonly int _lessonId;
        private readonly string _newVideoUrlToSimulate;

        public RaceSimulatingVideoTranscodingService(
            MonsaEdu.Infrastructure.Persistence.ApplicationDbContext db, int lessonId, string newVideoUrlToSimulate)
        {
            _db = db;
            _lessonId = lessonId;
            _newVideoUrlToSimulate = newVideoUrlToSimulate;
        }

        public bool IsEnabled => true;

        public async Task<string?> TranscodeToAdaptiveHlsAsync(string sourceVideoUrl, string storageFolder, CancellationToken cancellationToken = default)
        {
            var lesson = _db.Lessons.Single(l => l.Id == _lessonId);
            lesson.VideoUrl = _newVideoUrlToSimulate;
            await _db.SaveChangesAsync(cancellationToken);
            return "https://cdn.example.com/hls/lesson-1/master.m3u8";
        }
    }
}
