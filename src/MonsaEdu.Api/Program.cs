using Hangfire;
using Hangfire.Dashboard;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.StaticFiles;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MonsaEdu.Api.Middleware;
using MonsaEdu.Application;
using MonsaEdu.Application.Jobs;
using MonsaEdu.Domain.Constants;
using MonsaEdu.Infrastructure;
using MonsaEdu.Infrastructure.Hubs;
using MonsaEdu.Infrastructure.Identity;
using System.Threading.RateLimiting;
using Serilog;
using Serilog.Events;
using Serilog.Exceptions;

// Bootstrap logger: بيشتغل قبل ما الـ Host يتبني بالكامل، عشان نقدر نلقط ونسجّل أي Exception
// يحصل أثناء تهيئة الخدمات نفسها (مثلًا فشل قراءة appsettings أو مشكلة في DI) - بدون ده، أي كراش
// في المرحلة دي كان بيروح على الـ Console الافتراضي بس (أو يختفي تمامًا لو الـ process اتلف فجأة
// جوّه Docker) من غير أي أثر منظم نقدر نبحث فيه بعدين.
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    Log.Information("بدء تشغيل MonsaEdu API...");

var builder = WebApplication.CreateBuilder(args);

// استبدال الـ Logging provider الافتراضي بـ Serilog، مُهيّأ من قسم "Serilog" في appsettings.json
// (لو موجود) + الإعدادات البرمجية هنا كقيم افتراضية. المزايا الأساسية اللي بنكسبها هنا:
// - Structured Logging: كل log بيتسجل كـ JSON مع بياناته منظمة (مش نص حر بس)، فيبقى ممكن تبحث/تفلتر
//   فيه فعليًا في أدوات زي Seq/ELK/Grafana Loki بدل ما تفتش يدوي في ملف نصي ضخم
// - RequestId/CorrelationId تلقائي لكل طلب (عبر UseSerilogRequestLogging تحت) - فتقدر تتبّع كل
//   اللوجات المرتبطة بطلب واحد بعينه حتى لو المشكلة عبرت أكتر من Handler/Service
// - ملفات دوّارة يوميًا (Rolling File) بدل ملف واحد بيكبر لحد ما يبوّظ القرص
builder.Host.UseSerilog((context, services, loggerConfig) =>
{
    loggerConfig
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .Enrich.WithExceptionDetails()
        .Enrich.WithProperty("Application", "MonsaEdu.Api")
        .Enrich.WithEnvironmentName()
        .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
        .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
        .WriteTo.Console(outputTemplate:
            "[{Timestamp:HH:mm:ss} {Level:u3}] {SourceContext}{NewLine}{Message:lj}{NewLine}{Exception}")
        .WriteTo.File(
            path: "logs/monsaedu-.log",
            rollingInterval: RollingInterval.Day,
            retainedFileCountLimit: 30,
            outputTemplate:
                "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {SourceContext}{NewLine}{Message:lj}{NewLine}{Exception}");
});

// رفع حد حجم الطلب الافتراضي في Kestrel (~28.6 ميجابايت) عشان رفع فيديوهات الدروس (لحد 2 جيجابايت) ميترفضش
// قبل ما يوصل لمنطق التحقق بتاعنا في FilesController. الحدود الفعلية لكل نوع رفع متحكم فيها هناك تحديدًا
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 2_100_000_000;
});

// ===== الخدمات =====
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// فحص صحة حقيقي: بيتأكد إن قاعدة البيانات فعليًا قادرة يتوصلها (مش بس إن الـ API نفسه شغال).
// عكس /health القديم اللي كان بيرجع "healthy" دايمًا حتى لو الداتابيز واقعة تمامًا - فايدته
// كانت شكلية بس (أي Load Balancer هيفضل يوجّه traffic لسيرفر مش قادر يخدم أي طلب حقيقي فيه بيانات).
// بنستخدم IHealthCheck يدوي (CanConnectAsync) بدل حزمة Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore
// عشان نتفادى إضافة NuGet package جديد لحاجة بسيطة زي دي.
builder.Services.AddHealthChecks()
    .AddCheck<MonsaEdu.Api.Health.DatabaseHealthCheck>("database", tags: new[] { "ready" });

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        // كل الـ Enums (PaymentMethod, SubscriptionStatus, QuestionType...) بترجع كنصوص ("Card" مش 0)
        // عشان تتطابق مع كل الـ Types المعرّفة في الفرونت إند كـ Union Types نصية
        options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
    });
builder.Services.AddEndpointsApiExplorer();

// نفس السبب اللي فوق - الحد الافتراضي لجسم الـ multipart/form-data (128 ميجابايت) أقل من أقصى حجم فيديو مسموح بيه
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 2_100_000_000;
});

builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "MonsaEdu API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new()
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header
    });
});

// مينفعش نستخدم AllowAnyOrigin() هنا لأن SignalR بيبعت الطلبات بـ credentials: include،
// والمتصفح بيرفض أي استجابة فيها Access-Control-Allow-Origin: * لما يكون فيه Credentials.
// فلازم نحدد الأصول المسموحة صراحةً (من appsettings.json: Cors:AllowedOrigins) ونفعّل AllowCredentials.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? new[] { "http://localhost:5173", "https://localhost:5173" };

builder.Services.AddCors(options =>
{
    options.AddPolicy("DefaultCors", policy =>
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials());
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Convert.FromBase64String(builder.Configuration["Jwt:Secret"]!))
        };

        // اتصالات SignalR (WebSocket) مش بتقدر تبعت Authorization Header عادي،
        // فبنقبل التوكن من الـ Query String بس لمسارات الـ Hub تحديدًا
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    })
    // سكيم منفصل بـ Cookie، مستخدم بس للوصول للوحة تحكم Hangfire (/hangfire) من متصفح عادي
    // (راجع الشرح في HangfireDashboardAuthorizationFilter و HangfireAuthController).
    // ماله علاقة بمصادقة الـ API العادية (JWT) خالص - سكيم افتراضي للتطبيق يفضل JwtBearer.
    .AddCookie(HangfireDashboardAuthorizationFilter.CookieScheme, options =>
    {
        options.LoginPath = "/hangfire-login";
        options.Cookie.Name = "MonsaEdu.HangfireAuth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        // SameAsRequest بدل Always عشان يشتغل في التطوير المحلي على HTTP كمان،
        // لكن خلف HTTPS الحقيقي (الإنتاج) هيتبعت كـ Secure تلقائيًا
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = TimeSpan.FromHours(4);
        options.SlidingExpiration = false;
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("SuperAdminOnly", p => p.RequireRole("SuperAdmin"));
    options.AddPolicy("AdminOrAbove", p => p.RequireRole("SuperAdmin", "Admin"));
    options.AddPolicy("TeacherOnly", p => p.RequireRole("Teacher"));
    options.AddPolicy("StudentOnly", p => p.RequireRole("Student"));
    options.AddPolicy("ParentOnly", p => p.RequireRole("Parent"));

    // صلاحيات دقيقة (Fine-Grained Permissions): كل كود من PermissionCodes.All بقى ليه Policy
    // بنفس الاسم، بيتحقق إن التوكن فيه Claim من نوع "permission" بنفس الكود ده (راجع
    // JwtService.GenerateAccessToken اللي بيحطهم وقت تسجيل الدخول/التسجيل/تجديد التوكن، وDataSeeder
    // اللي بيحدد مين من الأدوار له كل كود). ده أدق من "AdminOrAbove" لأنه بيفرّق مثلًا بين
    // Admin عادي (معندوش governorates.manage) وSuperAdmin (معاه كل الصلاحيات) - راجع AdminController
    foreach (var code in PermissionCodes.All)
        options.AddPolicy(code, p => p.RequireClaim(JwtService.PermissionClaimType, code));
});

// تقييد صارم لنقاط الدخول والتسجيل واستعادة كلمة المرور - حماية من هجمات تخمين كلمة المرور (Brute Force)
// ومحاولات إرسال إيميلات/أكواد بكميات كبيرة. التقييد لكل IP (لا نعتمد على هوية المستخدم لأن أغلب هذه النقاط قبل تسجيل الدخول)
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy("AuthPolicy", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            }));

    // policy منفصلة لـ refresh-token: عكس login/register دي مش نقطة تخمين (محتاجة كوكي httpOnly
    // صالح أصلًا عشان تنجح)، وبتتنادى تلقائيًا من الفرونت اند (فتح التطبيق/كل تاب/تجديد كل ساعة)
    // مش بفعل يدوي من مستخدم، فمنطقي يكون سقفها أعلى بكتير عشان متتشاركش نفس الـ 5/دقيقة مع
    // الـ login وتقفل على المستخدم فجأة (429) لمجرد إنه فاتح أكتر من تاب أو الصفحة عملت remount
    options.AddPolicy("RefreshTokenPolicy", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(1),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            }));

    // ===== حدود خاصة بميزات الذكاء الاصطناعي (بند 3.14) =====
    // مختلفة عن AuthPolicy فوق في نقطة جوهرية: دي مش حماية من هجمات (تخمين باسورد..)، دي حماية
    // من التكلفة الفعلية - كل استدعاء ناجح لـ IEducationalContentAiClient/IStudyAssistantAiClient
    // بيتحاسب عليه فلوس فعليًا عند Anthropic بغض النظر عن نية المستخدم (طالب بيضغط بسرعة من
    // فضول أو بالغلط، مش بس مستخدم خبيث). ولأن كل الـ Endpoints دي محتاجة [Authorize] أصلًا،
    // التقييد هنا بمعرّف المستخدم (Claim) مش بالـ IP - أدق وأعدل من IP لوحده (متعدد طلاب على
    // نفس شبكة المدرسة/البيت متيبقوش شريكين في نفس الحصة، وطالب واحد بيغيّر شبكته منقدرش يتحايل)
    static string AiUserPartitionKey(HttpContext context)
        => context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
           ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    // توليد الأسئلة/التلخيص/خطة المذاكرة: استدعاءات "دفعة واحدة" أثقل نسبيًا (فيها أحيانًا ملف
    // PDF مرفق كمان) ومش المفروض المستخدم يطلبها كتير متتالي في وقت قصير أصلًا (يراجع النتيجة
    // الأولى قبل ما يطلب تانية) - سقف أضيق نسبيًا
    options.AddPolicy("AiGenerationPolicy", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: AiUserPartitionKey(context),
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(10),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            }));

    // محادثة المساعد الدراسي: طبيعتها تفاعلية (رسائل متتالية في نفس الجلسة)، فسقفها أوسع عشان
    // متقفلش على طالب بيسأل أسئلة متابعة عادية، لكن لسه فيه حد أقصى معقول لمنع إساءة الاستخدام
    options.AddPolicy("AiChatPolicy", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: AiUserPartitionKey(context),
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 20,
                Window = TimeSpan.FromMinutes(5),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            }));
});

// حماية إضافية: لو حد نسي يغيّر Jwt:Secret وشغّل السيرفر بـ ASPNETCORE_ENVIRONMENT=Production بالقيمة
// التجريبية الافتراضية زي ما هي، السيرفر يرفض يقلع خالص بدل ما يشتغل بمفتاح توقيع معروف للعامة
// (لو حد شاف نفس المفتاح ده في نسخة تانية من المشروع هيقدر يزوّر توكنات JWT صالحة لأي مستخدم)
const string DefaultDevJwtSecret = "c7B3+254TE4tYeIu1POJFrQvS7aeKefb481t2vhKtjs=";
if (builder.Environment.IsProduction() &&
    builder.Configuration["Jwt:Secret"] == DefaultDevJwtSecret)
{
    throw new InvalidOperationException(
        "لازم تغيّر Jwt:Secret لقيمة حقيقية خاصة بيك قبل التشغيل في بيئة Production " +
        "(متغير البيئة Jwt__Secret). توليد قيمة جديدة: openssl rand -base64 32");
}

// إعداد قراءة هيدرز X-Forwarded-For / X-Forwarded-Proto من البروكسي (Nginx/Load Balancer/CDN).
// بدون ده، RemoteIpAddress بيبقى IP البروكسي نفسه لكل الطلبات، مش IP المستخدم الحقيقي - وده بيكسر
// الـ Rate Limiting بالكامل (partition واحد لكل المستخدمين بدل partition لكل مستخدم) في أي نشر
// حقيقي خلف بروكسي. بنحدد KnownProxies/KnownNetworks صراحةً من appsettings (مش نمسحهم بالكامل)
// عشان محدش يقدر يزوّر X-Forwarded-For من برّه ويتجاوز الـ rate limit.
var forwardedHeadersOptions = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
};
var knownProxies = builder.Configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [];
foreach (var proxyIp in knownProxies)
{
    if (System.Net.IPAddress.TryParse(proxyIp, out var ip))
        forwardedHeadersOptions.KnownProxies.Add(ip);
}
// لو مفيش بروكسي معروف متسجّل في appsettings (مثلًا بيئة تطوير محلية)، سيبها بالإعداد الافتراضي
// (بس شبكة محلية/loopback) بدل ما نمسحها بالكامل ونثق في أي IP.

var app = builder.Build();

app.UseForwardedHeaders(forwardedHeadersOptions);

// بيسجّل سطر واحد منظم لكل طلب HTTP (Method + Path + StatusCode + المدة بالميلي ثانية)، بديل عن
// اللوجات الافتراضية المبعثرة (كذا سطر Information لكل طلب من ASP.NET Core نفسه). لازم يجي بدري
// في الـ Pipeline عشان يقيس المدة الكاملة الفعلية للطلب من أوله لآخره
app.UseSerilogRequestLogging(options =>
{
    // بنستبعد /health/live و/health/ready من اللوج عشان منغرقش اللوج بآلاف السطور المتكررة
    // من فحوصات Load Balancer الدورية (كل كام ثانية) اللي مالهاش قيمة تشخيصية حقيقية
    options.GetLevel = (httpContext, elapsed, ex) =>
        ex != null ? LogEventLevel.Error
        : httpContext.Request.Path.StartsWithSegments("/health") ? LogEventLevel.Verbose
        : httpContext.Response.StatusCode > 499 ? LogEventLevel.Error
        : LogEventLevel.Information;
});

// ===== تجهيز قاعدة البيانات + البيانات الأساسية (Roles/Permissions/Governorates/Grades) =====
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<MonsaEdu.Infrastructure.Persistence.ApplicationDbContext>();
    await db.Database.MigrateAsync();
    await MonsaEdu.Infrastructure.Persistence.DataSeeder.SeedAsync(db, app.Environment, app.Configuration);
}

// ===== الـ Pipeline =====
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

if (app.Environment.IsProduction())
{
    // HSTS: بيقول للمتصفح "متتصلش بالموقع ده تاني إلا HTTPS" حتى لو المستخدم كتب http:// أو ضغط
    // على لينك قديم - بيقفل نافذة هجوم Downgrade/SSL-strip بعد أول زيارة ناجحة بـ HTTPS.
    // مش بنفعّلها في Development عشان مايبوظش لو حد بيجرب على http://localhost عادي
    app.UseHsts();
}

// هيدرز أمان عامة على كل استجابة (API + الملفات المرفوعة اللي بتتقدّم عن طريق UseStaticFiles
// تحت) - دفاع إضافي (Defense in Depth) مش بديل عن التحقق من الملفات نفسها وقت الرفع
// (راجع FileSignatureValidator)، لكنه بيقفل مسارات هجوم تانية زي:
// - X-Content-Type-Options: nosniff → يمنع المتصفح إنه "يخمّن" نوع ملف مرفوع (MIME Sniffing)
//   ويحاول يشغّله كـ HTML/JS حتى لو الامتداد/الـ Content-Type بيقول حاجة تانية
// - X-Frame-Options: DENY → يمنع حد يحط الموقع جوه <iframe> في موقع تاني (Clickjacking)
// - Referrer-Policy → يمنع تسريب الـ URL الكامل (ممكن يكون فيه Token في الـ Query String
//   زي رابط استعادة كلمة المرور) لموقع تالت لما المستخدم يضغط على لينك خارجي
app.Use(async (context, next) =>
{
    context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
    context.Response.Headers.Append("X-Frame-Options", "DENY");
    context.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");
    await next();
});

app.UseStaticFiles(new StaticFileOptions
{
    // الأنواع الافتراضية في ASP.NET Core معرفهاش امتدادات HLS (.m3u8/.ts) - وبما إن
    // X-Content-Type-Options: nosniff مفعّل فوق (بيمنع المتصفح/المشغّل من "تخمين" النوع)،
    // لازم نضيفهم صراحةً وإلا ملفات البث التكيفي (راجع FfmpegVideoTranscodingService) هترجع
    // بـ Content-Type عام (application/octet-stream) وبعض المشغّلات هترفض تتعامل معاها.
    // ⚠️ بنبدأ من provider جديد افتراضي (فيه كل الأنواع المعروفة زي jpg/png/pdf/mp4...) ونضيفله
    // بس - مش بنستبدله بالكامل، وإلا هنكسر Content-Type لكل الملفات التانية المرفوعة قبل كده
    ContentTypeProvider = CreateStaticFileContentTypeProvider(),
    OnPrepareResponse = ctx =>
    {
        // كل ملف مرفوع (راجع LocalDiskFileStorageService.UploadAsync) بيتخزن باسم فريد
        // (Guid.NewGuid) مرة واحدة وميتغيّرش بعد كده - استبدال صورة الغلاف مثلًا بيرفع ملف
        // جديد بـ URL جديد، مش بيعدّل نفس الملف القديم. يعني تخزين طويل الأمد (Cache-Control:
        // immutable) آمن 100%: المتصفح مش هيحتاج يعيد تحميل نفس رابط الصورة تاني أبدًا، وده
        // بيلغي إعادة تحميل صور الكورسات/البروفايل من الصفر في كل زيارة للصفحة الرئيسية
        ctx.Context.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
    },
});
app.UseCors("DefaultCors");
app.UseAuthentication();
// UseRateLimiter لازم يجي بعد UseAuthentication (وقبل UseAuthorization) - مش قبله زي ما كان
// شكله بديهي الأول. AuthPolicy/RefreshTokenPolicy بتقسّم بالـ IP بس (مش محتاجين هوية، شغالين
// عادي في أي ترتيب)، لكن AiGenerationPolicy/AiChatPolicy (راجع الشرح فوق) بتقسّم بمعرّف
// المستخدم من الـ Claims - ولو الترتيب فضل زي الأول (Rate Limiter قبل Authentication)،
// HttpContext.User كان هيبقى لسه فاضي وقت ما الـ partition key بيتحسب، فكل الطلاب كانوا
// هيتحسبوا كـ "مستخدم واحد" (IP الشبكة) بدل كل واحد لوحده - يهزم الغرض من التقسيم بالهوية.
// UseAuthentication بس بيملأ HttpContext.User من التوكن (مش بيرفض حاجة)، فترتيبه قبل
// Rate Limiter آمن 100% ومفيش أي تأثير على AuthPolicy/RefreshTokenPolicy القديمين
app.UseRateLimiter();
app.UseAuthorization();

// نقطتين فحص صحة متاحتين دايمًا في أي بيئة (Development أو Production)، متفرّقتين عن قصد لأنهم
// بيجاوبوا سؤالين مختلفين (نفس التفرقة المعروفة في Kubernetes/Docker Swarm بين Liveness وReadiness):
//
// - /health/live: "الـ process نفسه شغال؟" - رد سريع بدون أي I/O، مفيش فحص لقاعدة البيانات هنا عمدًا.
//   لو ده فشل، معناها الـ process تعلّق أو مات فعلًا - القرار المناسب هنا "Restart الحاوية".
// - /health/ready: "السيرفر جاهز يخدم طلبات فيها بيانات فعلًا؟" - بيتحقق من الاتصال بقاعدة البيانات
//   حقيقةً (راجع DatabaseHealthCheck). لو ده فشل بينما /health/live لسه ناجح، معناها المشكلة في
//   الاتصال بالداتابيز مش في الـ API نفسه - القرار المناسب هنا "وقف توجيه Traffic ده الـ instance"
//   (مش Restart، لأن إعادة تشغيل الـ API نفسه مش هتصلّح مشكلة شبكة/قاعدة بيانات).
//
// عكس /swagger اللي بيتفعّل بس في Development.
app.MapGet("/health/live", () => Results.Ok(new { status = "healthy" })).AllowAnonymous();

app.MapHealthChecks("/health/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    ResponseWriter = async (httpContext, report) =>
    {
        httpContext.Response.ContentType = "application/json";
        var payload = new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString(),
                description = e.Value.Description,
                durationMs = e.Value.Duration.TotalMilliseconds
            })
        };
        await httpContext.Response.WriteAsJsonAsync(payload);
    }
}).AllowAnonymous();

app.MapControllers();
app.MapHub<ChatHub>("/hubs/chat");

// لوحة تحكم Hangfire - للإدارة بس (راجع HangfireDashboardAuthorizationFilter)
app.UseHangfireDashboard("/hangfire", new DashboardOptions
{
    Authorization = new[] { new HangfireDashboardAuthorizationFilter() }
});

// ===== المهام المجدولة (Hangfire) =====
// تعبيرات Cron هنا بتوقيت UTC (نفس توقيت السيرفر افتراضيًا). عدّلها حسب احتياجك لو محتاج توقيت مختلف
RecurringJob.AddOrUpdate<ExpireSubscriptionsJob>(
    "expire-subscriptions", job => job.ExecuteAsync(CancellationToken.None), Cron.Daily(1));

RecurringJob.AddOrUpdate<SendSubscriptionExpiryRemindersJob>(
    "subscription-expiry-reminders", job => job.ExecuteAsync(CancellationToken.None), Cron.Daily(8));

RecurringJob.AddOrUpdate<SendAssignmentDueReminderJob>(
    "assignment-due-reminders", job => job.ExecuteAsync(CancellationToken.None), Cron.Daily(8, 5));

RecurringJob.AddOrUpdate<SendLiveSessionStartingReminderJob>(
    "live-session-starting-reminders", job => job.ExecuteAsync(CancellationToken.None), "*/15 * * * *");

RecurringJob.AddOrUpdate<CleanupExpiredDataJob>(
    "cleanup-expired-data", job => job.ExecuteAsync(CancellationToken.None), Cron.Daily(3));

app.Run();

// بيرجّع FileExtensionContentTypeProvider فيه كل الأنواع المعروفة الافتراضية + امتدادات HLS
// (راجع الكومنت عند UseStaticFiles فوق) - Local function بدل استدعاء مباشر عشان يبقى واضح
// إنه بيبني provider جديد كامل، مش بيعدّل واحد مشترك من مكان تاني بالغلط
static FileExtensionContentTypeProvider CreateStaticFileContentTypeProvider()
{
    var provider = new FileExtensionContentTypeProvider();
    provider.Mappings[".m3u8"] = "application/vnd.apple.mpegurl";
    provider.Mappings[".ts"] = "video/mp2t";
    return provider;
}
}
catch (Exception ex) when (ex is not Microsoft.Extensions.Hosting.HostAbortedException)
{
    // HostAbortedException بيتترمي عمدًا من `dotnet ef migrations` وأدوات EF Core CLI التانية
    // (بتبني الـ Host جزئيًا بس عشان تقرأ إعدادات الاتصال، من غير ما تشغّله فعليًا) - لو سجّلناه
    // كـ Fatal هنا هيبان وكأن فيه مشكلة حقيقية كل مرة حد يعمل migration جديدة، فبنستبعده عمدًا
    Log.Fatal(ex, "MonsaEdu API فشل في الإقلاع");
    throw;
}
finally
{
    // بيضمن إن آخر اللوجات (خصوصًا لو فيه Sink بيكتب بشكل غير متزامن) تتكتب فعليًا قبل ما الـ
    // process يقفل، بدل ما تضيع لو الإقفال حصل فجأة
    Log.CloseAndFlush();
}
