using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Caching;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Home.Queries.GetPlatformStats;

// إحصائيات عامة للمنصة كلها (شريط الثقة بالصفحة الرئيسية) - أرقام حقيقية من قاعدة البيانات،
// مش قيم ثابتة أو مُبالغ فيها. بيانات بطيئة التغيير جدًا (عدد الطلاب مش هيتغيّر كل ثانية) وده
// أكتر Endpoint هيتزار على الصفحة الرئيسية، فمرشّح واضح للكاش الموزّع لمدة أطول من الافتراضي
// (راجع ICacheableQuery) - مفيش داعي نحسبها من جديد لكل زائر.
public record GetPlatformStatsQuery : IRequest<PlatformStatsDto>, ICacheableQuery
{
    public string? CacheKey => "home:platform-stats";

    // أعلى من الافتراضي (15 دقيقة) عمدًا - الأرقام دي تقريبية بطبيعتها (شريط ثقة، مش لوحة تحكم
    // دقيقة)، فتأخّر ظهور طالب جديد في العداد لمدة ساعة مش مؤثر، وده بيقلل الحمل على الداتابيز
    public TimeSpan? Expiration => TimeSpan.FromHours(1);
}

public record PlatformStatsDto(int StudentsCount, int TeachersCount, int CoursesCount, int SubscriptionsCount);

public class GetPlatformStatsQueryHandler : IRequestHandler<GetPlatformStatsQuery, PlatformStatsDto>
{
    private readonly IApplicationDbContext _db;

    public GetPlatformStatsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<PlatformStatsDto> Handle(GetPlatformStatsQuery request, CancellationToken cancellationToken)
    {
        // بنعدّهم بالتتابع (مش Task.WhenAll) عمدًا - DbContext في EF Core مش Thread-safe، وتشغيل
        // كذا استعلام في نفس الوقت على نفس الـ context instance بيرمي استثناء وقت التشغيل
        // ("A second operation was started on this context before a previous operation completed").
        // الأربع استعلامات دي بسيطة جدًا (COUNT) فالتكلفة الإضافية من التتابع مهملة عمليًا.
        var studentsCount = await _db.Students.CountAsync(cancellationToken);
        var teachersCount = await _db.Teachers.CountAsync(t => t.IsApproved, cancellationToken);
        var coursesCount = await _db.Courses.CountAsync(c => c.IsPublished, cancellationToken);
        var subscriptionsCount = await _db.Subscriptions.CountAsync(cancellationToken);

        return new PlatformStatsDto(studentsCount, teachersCount, coursesCount, subscriptionsCount);
    }
}
