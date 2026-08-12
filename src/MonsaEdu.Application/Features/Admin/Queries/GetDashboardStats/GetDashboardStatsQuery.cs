using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Admin.Queries.GetDashboardStats;

public record GetDashboardStatsQuery : IRequest<DashboardStatsDto>;

public record TopCourseDto(int CourseId, string Title, string TeacherName, int SubscriptionsCount);

public record DailyRevenueDto(DateTime Date, decimal Amount);

public record DashboardStatsDto(
    int TotalStudents,
    int TotalTeachers,
    int PendingTeacherApprovals,
    int TotalCourses,
    int PublishedCourses,
    decimal RevenueThisMonth,
    int ActiveSubscriptions,
    int PendingWithdrawRequests,
    int PendingParentLinks,
    // نسبة النجاح: نسبة محاولات الامتحان المصحّحة اللي درجتها وصلت لنسبة النجاح الخاصة بالامتحان
    // (Exam.PassingPercentage) أو 50% كافتراضي لو المدرس ما حددش نسبة مخصصة عند إنشاء الامتحان (آخر 30 يوم)
    double? PassRate,
    // نسبة الحضور (حاضر + متأخر من إجمالي السجلات) آخر 30 يوم
    double? AttendanceRate,
    List<TopCourseDto> TopCourses,
    // الإيرادات اليومية آخر 30 يوم (يوم واحد لكل نقطة، بما فيها الأيام اللي مفيهاش أي دفعة
    // ناجحة - بتظهر بصفر) عشان كارت الإيرادات في Overview يعرض اتجاه حقيقي بدل رقم الشهر الثابت
    List<DailyRevenueDto> RevenueByDay);

public class GetDashboardStatsQueryHandler : IRequestHandler<GetDashboardStatsQuery, DashboardStatsDto>
{
    private readonly IApplicationDbContext _db;

    public GetDashboardStatsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<DashboardStatsDto> Handle(GetDashboardStatsQuery request, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var last30Days = now.AddDays(-30);

        var totalStudents = await _db.Students.CountAsync(cancellationToken);
        var totalTeachers = await _db.Teachers.CountAsync(cancellationToken);
        var pendingTeachers = await _db.Teachers.CountAsync(t => !t.IsApproved, cancellationToken);
        var totalCourses = await _db.Courses.CountAsync(cancellationToken);
        var publishedCourses = await _db.Courses.CountAsync(c => c.IsPublished, cancellationToken);

        var revenueThisMonth = await _db.Payments
            .Where(p => p.Status == PaymentStatus.Success && p.CreatedAt >= monthStart)
            .SumAsync(p => p.Amount, cancellationToken);

        var activeSubscriptions = await _db.Subscriptions
            .CountAsync(s => s.Status == SubscriptionStatus.Active && s.EndDate >= now, cancellationToken);

        var pendingWithdrawals = await _db.WithdrawRequests
            .CountAsync(w => w.Status == WithdrawStatus.Pending, cancellationToken);

        var pendingParentLinks = await _db.ParentStudentLinks
            .CountAsync(l => l.Status == LinkStatus.Pending, cancellationToken);

        // نسبة النجاح - بنستخدم نسبة النجاح المخصصة لكل امتحان (PassingPercentage) لو المدرس حددها
        // وقت الإنشاء، وإلا 50% كافتراضي معقول (نفس السلوك القديم)
        const int defaultPassingPercentage = 50;
        var gradedAttempts = await _db.ExamAttempts
            .Where(a => a.Status == ExamAttemptStatus.Graded && a.SubmittedAt >= last30Days)
            .Include(a => a.Exam)
            .Where(a => a.Exam.TotalMarks != null && a.Exam.TotalMarks > 0)
            .Select(a => new { a.TotalScore, TotalMarks = a.Exam.TotalMarks!.Value, a.Exam.PassingPercentage })
            .ToListAsync(cancellationToken);

        double? passRate = gradedAttempts.Count > 0
            ? Math.Round(gradedAttempts.Count(a =>
                (a.TotalScore ?? 0) >= a.TotalMarks * (a.PassingPercentage ?? defaultPassingPercentage) / 100m)
                * 100.0 / gradedAttempts.Count, 1)
            : null;

        // نسبة الحضور
        var attendanceRecords = await _db.Attendances
            .Where(a => a.RecordedAt >= last30Days)
            .Select(a => a.Status)
            .ToListAsync(cancellationToken);

        double? attendanceRate = attendanceRecords.Count > 0
            ? Math.Round(attendanceRecords.Count(s => s != AttendanceStatus.Absent) * 100.0 / attendanceRecords.Count, 1)
            : null;

        // أكثر المواد اشتراكًا (كل الوقت)
        var topCourseCounts = await _db.Subscriptions
            .GroupBy(s => s.CourseId)
            .Select(g => new { CourseId = g.Key, Count = g.Count() })
            .OrderByDescending(g => g.Count)
            .Take(5)
            .ToListAsync(cancellationToken);

        var topCourseIds = topCourseCounts.Select(c => c.CourseId).ToList();
        var courseDetails = await _db.Courses
            .Where(c => topCourseIds.Contains(c.Id))
            .Select(c => new { c.Id, c.Title, TeacherName = c.Teacher.User.FullName })
            .ToListAsync(cancellationToken);

        var topCourses = topCourseCounts
            .Join(courseDetails, tc => tc.CourseId, cd => cd.Id,
                (tc, cd) => new TopCourseDto(cd.Id, cd.Title, cd.TeacherName, tc.Count))
            .ToList();

        // الإيرادات اليومية آخر 30 يوم - بنجيب الدفعات الناجحة كقائمة وبنجمّعها في الذاكرة
        // (نفس أسلوب حساب نسبة النجاح ونسبة الحضور فوق) بدل GroupBy على مستوى الداتابيز، عشان
        // نقدر نعبّي الأيام اللي معندهاش أي دفعة بصفر بسهولة ونضمن استمرارية الخط في الرسم البياني
        var last30DaysStart = now.Date.AddDays(-29);
        var recentPayments = await _db.Payments
            .Where(p => p.Status == PaymentStatus.Success && p.CreatedAt >= last30DaysStart)
            .Select(p => new { p.CreatedAt, p.Amount })
            .ToListAsync(cancellationToken);

        var revenueByDate = recentPayments
            .GroupBy(p => p.CreatedAt.Date)
            .ToDictionary(g => g.Key, g => g.Sum(p => p.Amount));

        var revenueByDay = Enumerable.Range(0, 30)
            .Select(offset => last30DaysStart.AddDays(offset))
            .Select(date => new DailyRevenueDto(date, revenueByDate.GetValueOrDefault(date, 0)))
            .ToList();

        return new DashboardStatsDto(
            totalStudents, totalTeachers, pendingTeachers, totalCourses, publishedCourses,
            revenueThisMonth, activeSubscriptions, pendingWithdrawals, pendingParentLinks,
            passRate, attendanceRate, topCourses, revenueByDay);
    }
}
