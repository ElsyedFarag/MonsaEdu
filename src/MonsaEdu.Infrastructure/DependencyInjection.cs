using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MonsaEdu.Application.Common.Caching;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Common.Options;
using MonsaEdu.Application.Common.Services;
using MonsaEdu.Application.Jobs;
using MonsaEdu.Infrastructure.Ai;
using MonsaEdu.Infrastructure.Caching;
using MonsaEdu.Infrastructure.Files;
using MonsaEdu.Infrastructure.Identity;
using MonsaEdu.Infrastructure.Invoicing;
using MonsaEdu.Infrastructure.Notifications;
using MonsaEdu.Infrastructure.Payments;
using MonsaEdu.Infrastructure.Persistence;
using MonsaEdu.Infrastructure.Services;
using MonsaEdu.Infrastructure.SocialAuth;
using MonsaEdu.Infrastructure.Storage;
using StackExchange.Redis;
// ملحوظة: MonsaEdu.Infrastructure عنده FrameworkReference لـ Microsoft.AspNetCore.App بالفعل
// (مستخدم أصلًا لـ IHttpContextAccessor)، فمكتبة SignalR متاحة من غير أي NuGet إضافي.

namespace MonsaEdu.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<ApplicationDbContext>());

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<ICurrentUserProfileService, CurrentUserProfileService>();
        services.AddSingleton<IDateTime, DateTimeService>();
        services.AddSingleton<IJwtService, JwtService>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();

        services.Configure<NotificationSettings>(configuration.GetSection("Notifications"));
        services.AddHttpClient();
        services.AddScoped<INotificationDispatcher, RealNotificationDispatcher>();

        services.Configure<PaymentGatewaySettings>(configuration.GetSection("PaymentGateway"));
        services.AddScoped<IPaymentGatewayClient, PaymobGatewayClient>();

        services.AddSingleton<IImageProcessingService, ImageProcessingService>();

        services.Configure<FileStorageSettings>(configuration.GetSection("FileStorage"));
        var storageProvider = configuration.GetValue<string>("FileStorage:Provider") ?? "Local";
        if (string.Equals(storageProvider, "S3", StringComparison.OrdinalIgnoreCase))
            services.AddScoped<IFileStorageService, S3FileStorageService>();
        else
            services.AddScoped<IFileStorageService, LocalDiskFileStorageService>();

        services.Configure<SocialAuthSettings>(configuration.GetSection("SocialAuth"));
        services.AddScoped<ISocialAuthVerifier, GoogleFacebookAuthVerifier>();

        services.Configure<EssayGradingAiSettings>(configuration.GetSection("EssayGradingAi"));
        services.AddScoped<IEssayGradingAiClient, AnthropicEssayGradingClient>();

        // ميزات الذكاء الاصطناعي المتقدمة (بند 3.14 في وثيقة المتطلبات): توليد أسئلة/تلخيص من
        // محتوى الدرس، ومساعد دراسي تفاعلي + اقتراح خطة مذاكرة - نفس فلسفة EssayGradingAi بالظبط
        // (معطّلة افتراضيًا، اقتراح للمراجعة البشرية مش قرار نهائي تلقائي)
        services.Configure<EducationalContentAiSettings>(configuration.GetSection("EducationalContentAi"));
        services.AddScoped<IEducationalContentAiClient, AnthropicEducationalContentAiClient>();

        services.Configure<StudyAssistantAiSettings>(configuration.GetSection("StudyAssistantAi"));
        services.AddScoped<IStudyAssistantAiClient, AnthropicStudyAssistantAiClient>();

        // أسعار تقديرية لكل استدعاء AI ناجح - راجع الشرح الكامل في AiUsageCostSettings/GetAiUsageSummaryQuery
        services.Configure<AiUsageCostSettings>(configuration.GetSection("AiUsageCost"));

        services.AddScoped<IRemoteFileDownloader, HttpRemoteFileDownloader>();

        // تحويل الفيديو لصيغة HLS تكيفية في الخلفية (بند 4 - البث التكيفي) - راجع الشرح الكامل
        // في FfmpegVideoTranscodingService و TranscodeLessonVideoJob
        services.Configure<Video.VideoTranscodingSettings>(configuration.GetSection("VideoTranscoding"));
        services.AddScoped<IVideoTranscodingService, Video.FfmpegVideoTranscodingService>();
        services.AddScoped<IBackgroundJobScheduler, Jobs.HangfireBackgroundJobScheduler>();

        services.Configure<Referrals.ReferralSettings>(configuration.GetSection("Referral"));
        services.AddScoped<IReferralSettingsProvider, Referrals.ReferralSettingsProvider>();

        services.AddSignalR();
        services.AddScoped<IChatNotifier, Notifications.SignalRChatNotifier>();

        // نظام التحفيز (Gamification): نقاط + شارات + لوحة صدارة - راجع Application/Common/Services/GamificationService
        services.AddScoped<IGamificationService, GamificationService>();

        // توليد فواتير PDF قابلة للتحميل بعد أي عملية دفع ناجحة - راجع GetInvoicePdfQuery و PaymentsController
        services.AddScoped<IInvoicePdfGenerator, QuestPdfInvoiceGenerator>();

        // Hangfire للمهام المجدولة (تذكيرات، تجديد/انتهاء اشتراكات، تنظيف بيانات) - بيستخدم نفس قاعدة بيانات
        // SQL Server الموجودة أصلًا (بسكيما منفصلة خاصة بيه بيتنشئها تلقائيًا)، فمفيش حاجة إضافية للتشغيل محليًا
        services.AddHangfire(config => config
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UseSqlServerStorage(configuration.GetConnectionString("DefaultConnection")));
        services.AddHangfireServer();

        // كاش موزّع (Distributed Cache) - راجع MonsaEdu.Application.Common.Caching للتفاصيل
        // (ICacheableQuery/ICacheInvalidatingCommand + الـ Pipeline Behaviours اللي بتستخدمهم).
        // "Memory" (الافتراضي) بيشتغل من غير أي إعداد إضافي على سيرفر واحد؛ "Redis" كاش موزّع
        // حقيقي مشترك بين أكتر من سيرفر - فعّله بتغيير Caching:Provider وحط Caching:Redis:ConnectionString.
        services.Configure<CacheOptions>(configuration.GetSection("Caching"));
        services.AddMemoryCache();

        var cacheProvider = configuration.GetValue<string>("Caching:Provider") ?? "Memory";
        if (string.Equals(cacheProvider, "Redis", StringComparison.OrdinalIgnoreCase))
        {
            services.Configure<RedisCacheSettings>(configuration.GetSection("Caching:Redis"));
            services.AddSingleton<IConnectionMultiplexer>(provider =>
            {
                var redisSettings = configuration.GetSection("Caching:Redis").Get<RedisCacheSettings>() ?? new RedisCacheSettings();
                var options = ConfigurationOptions.Parse(redisSettings.ConnectionString);
                // لو Redis مش متاح وقت التشغيل، التطبيق ميقعش - الكاش بس هيفضل Cache Miss دايمًا
                // (نفس فلسفة "يشتغل من غيره" في المشروع ده) لحد ما الاتصال يرجع يشتغل تاني
                options.AbortOnConnectFail = false;
                return ConnectionMultiplexer.Connect(options);
            });
            services.AddSingleton<ICacheService, RedisCacheService>();
        }
        else
        {
            services.AddSingleton<ICacheService, MemoryCacheService>();
        }

        services.AddScoped<ExpireSubscriptionsJob>();
        services.AddScoped<SendSubscriptionExpiryRemindersJob>();
        services.AddScoped<SendAssignmentDueReminderJob>();
        services.AddScoped<SendLiveSessionStartingReminderJob>();
        services.AddScoped<CleanupExpiredDataJob>();

        return services;
    }
}
