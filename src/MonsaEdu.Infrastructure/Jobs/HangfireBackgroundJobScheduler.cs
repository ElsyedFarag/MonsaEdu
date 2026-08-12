using Hangfire;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Jobs;

namespace MonsaEdu.Infrastructure.Jobs;

// تنفيذ IBackgroundJobScheduler الفعلي عن طريق Hangfire - الجزء الوحيد في الحل اللي عارف إن
// المهام الفورية (Fire-and-forget) بتتجدول بـ Hangfire.BackgroundJob تحديدًا. طبقة Application
// (والـ Handlers اللي بتحقن IBackgroundJobScheduler) معندهاش أي فكرة عن التفاصيل دي.
public class HangfireBackgroundJobScheduler : IBackgroundJobScheduler
{
    public void EnqueueLessonVideoTranscoding(int lessonId)
        => BackgroundJob.Enqueue<TranscodeLessonVideoJob>(job => job.ExecuteAsync(lessonId, CancellationToken.None));
}
