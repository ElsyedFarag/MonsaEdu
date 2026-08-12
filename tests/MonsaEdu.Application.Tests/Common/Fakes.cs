using MediatR;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Tests.Common;

// بدائل بسيطة يدوية (Test Doubles) بدل مكتبة Mocking خارجية - كافية جدًا للواجهات الصغيرة دي
// وبتقلل عدد الاعتماديات في مشروع الاختبارات.

// هاشينج وهمي وسريع (مش BCrypt الحقيقي) - كافي لاختبار منطق الـ Handler نفسه (صح/غلط)
// من غير ما نبطّئ الاختبارات بحساب BCrypt الحقيقي (مكلف عمدًا في الإنتاج)
public class FakePasswordHasher : IPasswordHasher
{
    public string Hash(string password) => $"hashed:{password}";
    public bool Verify(string password, string hash) => hash == $"hashed:{password}";
}

public class FakeJwtService : IJwtService
{
    public int GenerateAccessTokenCallCount { get; private set; }

    public string GenerateAccessToken(User user, IList<string> roles, IList<string> permissions)
    {
        GenerateAccessTokenCallCount++;
        return $"fake-access-token-{user.Id}";
    }

    public string GenerateRefreshToken() => Guid.NewGuid().ToString("N");

    public string HashRefreshToken(string rawToken) => $"hashed:{rawToken}";
}

public class FakeNotificationDispatcher : INotificationDispatcher
{
    public List<string> SentEmails { get; } = new();
    public List<string> SentSms { get; } = new();
    public List<int> SentPushToUserIds { get; } = new();
    public List<string> SentWhatsApp { get; } = new();

    public Task SendEmailAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default)
    {
        SentEmails.Add(toEmail);
        return Task.CompletedTask;
    }

    public Task SendSmsAsync(string toPhone, string message, CancellationToken cancellationToken = default)
    {
        SentSms.Add(toPhone);
        return Task.CompletedTask;
    }

    public Task SendPushAsync(int userId, string title, string body, CancellationToken cancellationToken = default)
    {
        SentPushToUserIds.Add(userId);
        return Task.CompletedTask;
    }

    public Task SendWhatsAppAsync(string toPhone, string message, CancellationToken cancellationToken = default)
    {
        SentWhatsApp.Add(toPhone);
        return Task.CompletedTask;
    }
}

// بديل بسيط لـ ISender (MediatR) - بعض الـ Handlers بتنادي أوامر تانية جوّها (زي إرسال إشعار)
// عن طريق ISender بدل ما تحقن الـ Handler التاني مباشرة. بنسجّل بس أي طلب اتبعت عشان نتأكد
// إنه فعلًا اتبعت من غير ما ننفّذ منطق الأمر التاني نفسه (ده مسؤولية اختبار تاني منفصل)
public class FakeSender : ISender
{
    public List<object> SentRequests { get; } = new();

    // بعض الـ Handlers (زي ميزات الذكاء الاصطناعي - راجع GenerateExamQuestionsCommandHandler)
    // بتنادي GetPlatformSettingsQuery جوّاها عن طريق ISender وبتعتمد فعليًا على القيمة الراجعة
    // (مش مجرد "استدعاء جانبي" زي إرسال إشعار). الاختبار اللي محتاج يتحكم في القيمة دي بيسجّلها
    // هنا مقدمًا بنوع الطلب - أي طلب تاني غير مسجّل هنا بيرجع default(TResponse) زي الأول بالظبط
    public Dictionary<Type, object?> Responses { get; } = new();

    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        SentRequests.Add(request);
        if (Responses.TryGetValue(request.GetType(), out var response))
            return Task.FromResult((TResponse)response!);
        return Task.FromResult(default(TResponse)!);
    }

    // نسخة MediatR الأحدث المستخدمة هنا (زي 12.4.1+) أضافت overload تالت لـ ISender خاص بالأوامر
    // اللي مالهاش قيمة راجعة (IRequest بدون <TResponse>) - عشان كده لازم يتنفّذ هنا كمان جنب
    // الاتنين التانيين، وإلا الكلاس مش هيعتبر مطابق للـ Interface بالكامل (CS0535)
    public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default)
        where TRequest : IRequest
    {
        SentRequests.Add(request!);
        return Task.CompletedTask;
    }

    public Task<object?> Send(object request, CancellationToken cancellationToken = default)
    {
        SentRequests.Add(request);
        return Task.FromResult<object?>(null);
    }

    public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken cancellationToken = default)
        => throw new NotImplementedException("مش مستخدم في الاختبارات الحالية - راجع FakeSender لو Handler جديد محتاجه");

    public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken cancellationToken = default)
        => throw new NotImplementedException("مش مستخدم في الاختبارات الحالية - راجع FakeSender لو Handler جديد محتاجه");
}

public class FakeGamificationService : IGamificationService
{
    public List<(int StudentId, int Points, PointReason Reason)> AwardedPoints { get; } = new();

    public Task AwardPointsAsync(
        int studentId,
        int points,
        PointReason reason,
        string? referenceType = null,
        int? referenceId = null,
        CancellationToken cancellationToken = default)
    {
        AwardedPoints.Add((studentId, points, reason));
        return Task.CompletedTask;
    }
}

// إعدادات نظام الإحالة القابلة للتحكم فيها من كل اختبار على حدة (بدل قراءتها من قاعدة بيانات
// إعدادات حقيقية) - القيم الافتراضية هنا مطابقة لقيم منطقية معقولة، وكل اختبار يقدر يغيّرها
public class FakeReferralSettingsProvider : IReferralSettingsProvider
{
    public bool Enabled { get; set; } = true;
    public decimal ReferrerRewardAmount { get; set; } = 50m;
    public decimal ReferredDiscountPercentage { get; set; } = 10m;
}

// بوابة دفع وهمية - بترجع رابط تحويل ثابت شكلي بدل ما تنادي Paymob فعليًا. بنسجّل كل نداء
// عشان الاختبارات تتأكد إن الـ Handler نادى البوابة (أو ماناداهاش، زي حالة الخصم الكامل 100%)
public class FakePaymentGatewayClient : IPaymentGatewayClient
{
    public List<PaymentCheckoutRequest> CheckoutRequests { get; } = new();
    public string? RedirectUrlToReturn { get; set; } = "https://pay.example.com/checkout/fake";

    public Task<PaymentCheckoutSession?> CreateCheckoutSessionAsync(
        PaymentCheckoutRequest request, CancellationToken cancellationToken = default)
    {
        CheckoutRequests.Add(request);
        return Task.FromResult(RedirectUrlToReturn is null ? null : new PaymentCheckoutSession(RedirectUrlToReturn));
    }

    public PaymobCallbackResult? VerifyAndParseCallback(string rawJsonBody, string? receivedHmac)
        => throw new NotImplementedException("مش مستخدم في اختبارات الـ Handlers الحالية - التحقق من الـ Webhook بيتم في الـ Controller.");
}

// ثلاث بدائل بسيطة لميزات الذكاء الاصطناعي المتقدمة (بند 3.14 في وثيقة المتطلبات) - كل واحدة
// IsEnabled=true افتراضيًا وبترجّع نتيجة "معلّبة" ثابتة، وكل اختبار يقدر يغيّر IsEnabled أو
// القيمة الراجعة لو محتاج يختبر مسار "الميزة مش متاحة"
public class FakeEducationalContentAiClient : IEducationalContentAiClient
{
    public bool IsEnabled { get; set; } = true;
    public GeneratedQuestionsResult? QuestionsResultToReturn { get; set; } =
        new(new List<GeneratedQuestionSuggestion>
        {
            new("سؤال تجريبي؟", QuestionType.MCQ, 1m, DifficultyLevel.Medium,
                new List<GeneratedChoiceSuggestion> { new("صح", true), new("غلط", false) }),
        });
    public LessonSummaryResult? SummaryResultToReturn { get; set; } = new("ملخص تجريبي.", new List<string> { "نقطة أولى" });
    public List<GenerateQuestionsAiRequest> QuestionRequestsReceived { get; } = new();
    public List<SummarizeContentAiRequest> SummarizeRequestsReceived { get; } = new();

    public Task<GeneratedQuestionsResult?> GenerateQuestionsAsync(GenerateQuestionsAiRequest request, CancellationToken cancellationToken = default)
    {
        QuestionRequestsReceived.Add(request);
        return Task.FromResult(IsEnabled ? QuestionsResultToReturn : null);
    }

    public Task<LessonSummaryResult?> SummarizeAsync(SummarizeContentAiRequest request, CancellationToken cancellationToken = default)
    {
        SummarizeRequestsReceived.Add(request);
        return Task.FromResult(IsEnabled ? SummaryResultToReturn : null);
    }
}

public class FakeStudyAssistantAiClient : IStudyAssistantAiClient
{
    public bool IsEnabled { get; set; } = true;
    public string? ReplyToReturn { get; set; } = "رد تجريبي من المساعد الدراسي.";
    public StudyPlanSuggestion? StudyPlanToReturn { get; set; } =
        new("نظرة عامة تجريبية.", new List<string> { "نقطة تركيز" }, new List<string> { "خطوة أسبوعية" });
    public List<StudyAssistantChatRequest> ChatRequestsReceived { get; } = new();
    public List<StudentPerformanceSnapshot> SnapshotsReceived { get; } = new();

    public Task<string?> AskAsync(StudyAssistantChatRequest request, CancellationToken cancellationToken = default)
    {
        ChatRequestsReceived.Add(request);
        return Task.FromResult(IsEnabled ? ReplyToReturn : null);
    }

    public Task<StudyPlanSuggestion?> SuggestStudyPlanAsync(StudentPerformanceSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        SnapshotsReceived.Add(snapshot);
        return Task.FromResult(IsEnabled ? StudyPlanToReturn : null);
    }
}

// بديل بسيط بيرجّع دايمًا null (زي رابط ملف مش موجود/مش قابل للتحميل) - كافي لاختبار مسار
// "مفيش PDF" بدون أي اعتماد فعلي على الشبكة. لو اختبار محتاج يحاكي وجود PDF فعلي، يقدر يغيّر BytesToReturn
public class FakeRemoteFileDownloader : IRemoteFileDownloader
{
    public DownloadedFile? BytesToReturn { get; set; }

    public Task<DownloadedFile?> DownloadAsync(string fileUrl, CancellationToken cancellationToken = default)
        => Task.FromResult(BytesToReturn);
}

// بديل بسيط لجدولة المهام الخلفية (راجع IBackgroundJobScheduler) - بيسجّل بس أي طلب تحويل
// فيديو اتطلب، من غير ما ينفّذ أي تحويل فعلي (ده مسؤولية اختبار TranscodeLessonVideoJob لوحده)
public class FakeBackgroundJobScheduler : IBackgroundJobScheduler
{
    public List<int> EnqueuedLessonIdsForTranscoding { get; } = new();

    public void EnqueueLessonVideoTranscoding(int lessonId) => EnqueuedLessonIdsForTranscoding.Add(lessonId);
}

// بديل بسيط لخدمة تحويل الفيديو (راجع IVideoTranscodingService) - بترجّع رابط "معلّب" ثابت
// أو null حسب IsEnabled، وبتسجّل كل طلب اتبعتلها عشان الاختبارات تتأكد من الـ Folder/الرابط المُمرّر
public class FakeVideoTranscodingService : IVideoTranscodingService
{
    public bool IsEnabled { get; set; } = true;
    public string? MasterPlaylistUrlToReturn { get; set; } = "https://cdn.example.com/hls/lesson-1/master.m3u8";
    public List<(string SourceVideoUrl, string StorageFolder)> RequestsReceived { get; } = new();

    public Task<string?> TranscodeToAdaptiveHlsAsync(string sourceVideoUrl, string storageFolder, CancellationToken cancellationToken = default)
    {
        RequestsReceived.Add((sourceVideoUrl, storageFolder));
        return Task.FromResult(IsEnabled ? MasterPlaylistUrlToReturn : null);
    }
}
