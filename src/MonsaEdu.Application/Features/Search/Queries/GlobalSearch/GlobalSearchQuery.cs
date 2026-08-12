using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Search.Queries.GlobalSearch;

// بحث موحّد يظهر في شريط التنقل بأي صفحة - بيرجّع أفضل كام نتيجة مواد ومدرسين مع بعض
// (مش صفحة نتائج كاملة، ده للـ Dropdown السريع؛ صفحة المواد الكاملة بتستخدم GetCoursesQuery
// بنفس مصطلح البحث لو الطالب دوس "عرض كل النتائج")
public record GlobalSearchQuery(string Term, int MaxResultsPerType = 5) : IRequest<GlobalSearchResultDto>;

public record GlobalSearchResultDto(List<SearchCourseDto> Courses, List<SearchTeacherDto> Teachers);

public record SearchCourseDto(int Id, string Title, string? CoverImageUrl, string TeacherName, string SubjectName);

public record SearchTeacherDto(int Id, string FullName, string? ProfileImageUrl, string? Bio, double AverageRating);

public class GlobalSearchQueryHandler : IRequestHandler<GlobalSearchQuery, GlobalSearchResultDto>
{
    private readonly IApplicationDbContext _db;

    public GlobalSearchQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<GlobalSearchResultDto> Handle(GlobalSearchQuery request, CancellationToken cancellationToken)
    {
        var term = request.Term?.Trim();
        if (string.IsNullOrWhiteSpace(term) || term.Length < 2)
            return new GlobalSearchResultDto([], []);

        var like = $"%{term}%";

        var courses = await _db.Courses
            .Include(c => c.Teacher).ThenInclude(t => t.User)
            .Include(c => c.Subject)
            .Where(c => c.IsPublished && (EF.Functions.Like(c.Title, like) || EF.Functions.Like(c.Teacher.User.FullName, like)))
            .OrderByDescending(c => c.CreatedAt)
            .Take(request.MaxResultsPerType)
            .Select(c => new SearchCourseDto(c.Id, c.Title, c.CoverImageUrl, c.Teacher.User.FullName, c.Subject.Name))
            .ToListAsync(cancellationToken);

        // قديمًا كنا بنجيب المدرسين المطابقين الأول (Take)، وبعدين نلف عليهم واحد واحد ونعمل
        // استعلامين منفصلين (Count + Average) لكل مدرس - يعني لو رجع 5 مدرسين كنا بنعمل 10
        // رحلات إضافية لقاعدة البيانات لكل ضغطة حرف بحث. دلوقتي بنحسب متوسط التقييم كـ subquery
        // جوه نفس الـ Select، فـ EF Core بيترجمها كلها لاستعلام SQL واحد شامل بدل الاستعلامات المتكررة
        // (ملحوظة: نفس الـ DbContext مش آمن للاستعلامات المتوازية، فده لسه استعلام واحد تسلسلي، بس
        // بقى بجولة واحدة لقاعدة البيانات بدل جولة لكل مدرس)
        var teacherDtos = await _db.Teachers
            .Include(t => t.User)
            .Where(t => t.IsApproved && EF.Functions.Like(t.User.FullName, like))
            .OrderBy(t => t.Id)
            .Take(request.MaxResultsPerType)
            .Select(t => new SearchTeacherDto(
                t.Id,
                t.User.FullName,
                t.User.ProfileImageUrl,
                t.Bio,
                _db.Reviews.Where(r => r.TeacherId == t.Id).Select(r => (double?)r.Rating).Average() ?? 0))
            .ToListAsync(cancellationToken);

        teacherDtos = teacherDtos.Select(t => t with { AverageRating = Math.Round(t.AverageRating, 1) }).ToList();

        return new GlobalSearchResultDto(courses, teacherDtos);
    }
}
