using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Features.LessonQuestions.Common;
using MonsaEdu.Infrastructure.Persistence;

namespace MonsaEdu.Infrastructure.Hubs;

// هَب SignalR للرسائل المباشرة والإشعارات الفورية.
// كل مستخدم بينضم تلقائيًا (وقت الاتصال) لمجموعة خاصة بمعرفه، عشان أي جزء في السيرفر يقدر
// يبعتله حدث فوري بمجرد معرفة UserId من غير ما يحتاج يعرف ConnectionId بتاعه.
[Authorize]
public class ChatHub : Hub
{
    // بنستخدم الكلاس الفعلي ApplicationDbContext مباشرة (مش الواجهة IApplicationDbContext) عشان
    // محتاجين DbSet<Teacher> اللي مش موجود على الواجهة (راجع IApplicationDbContext.cs) - آمن هنا
    // لأن ChatHub نفسه في طبقة Infrastructure أصلًا، فمفيش تسريب لتفاصيل البنية التحتية في Application
    private readonly ApplicationDbContext _db;

    public ChatHub(ApplicationDbContext db) => _db = db;

    public override async Task OnConnectedAsync()
    {
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is not null)
            await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(userId));

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is not null)
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(userId));

        await base.OnDisconnectedAsync(exception);
    }

    public static string GroupName(string userId) => $"user-{userId}";

    // مجموعات نقاش الدرس/المادة - العميل بينضم لها بس وهو فاتح شاشة الدرس أو صفحة المادة
    // (راجع lessonQaHub.ts في الفرونت إند) عشان يستقبل أحداث فورية (سؤال جديد/رد جديد/تصويت)
    // من غير ما يحتاج معرفة كل مستخدمي الدرس مقدمًا
    public static string LessonDiscussionGroupName(int lessonId) => $"lesson-qa-{lessonId}";
    public static string CourseDiscussionGroupName(int courseId) => $"course-qa-{courseId}";

    // ⚠️ لازم نتحقق هنا بالظبط من نفس صلاحية الوصول المستخدمة في AskLessonQuestionCommand/
    // GetLessonQuestionsQuery (LessonQuestionAccess) قبل ما نضيف المتصل للمجموعة - الأحداث
    // المبثوثة فيها بيانات حقيقية (اسم وصورة وسؤال الطالب اللي سأل)، فلو أي حد متصل يقدر
    // ينضم لأي lessonId/courseId بمجرد إنه Authenticated (من غير التحقق ده)، أي مستخدم غير
    // مشترك في مادة معيّنة كان هيقدر يتنصت على نقاش طلابها المشتركين فعليًا - ثغرة IDOR واضحة.
    public async Task JoinLessonDiscussion(int lessonId)
    {
        if (!await HasLessonAccessAsync(lessonId)) return;
        await Groups.AddToGroupAsync(Context.ConnectionId, LessonDiscussionGroupName(lessonId));
    }

    public Task LeaveLessonDiscussion(int lessonId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, LessonDiscussionGroupName(lessonId));

    public async Task JoinCourseDiscussion(int courseId)
    {
        if (!await HasCourseAccessAsync(courseId)) return;
        await Groups.AddToGroupAsync(Context.ConnectionId, CourseDiscussionGroupName(courseId));
    }

    public Task LeaveCourseDiscussion(int courseId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, CourseDiscussionGroupName(courseId));

    private async Task<bool> HasLessonAccessAsync(int lessonId)
    {
        try
        {
            var (studentId, teacherId, isPrivilegedStaff) = await ResolveViewerAsync();
            await LessonQuestionAccess.RequireLessonAccessAsync(
                _db, lessonId, studentId, teacherId, isPrivilegedStaff, Context.ConnectionAborted);
            return true;
        }
        catch (Exception ex) when (ex is ForbiddenAccessException or NotFoundException)
        {
            return false;
        }
    }

    private async Task<bool> HasCourseAccessAsync(int courseId)
    {
        try
        {
            var (studentId, teacherId, isPrivilegedStaff) = await ResolveViewerAsync();
            await LessonQuestionAccess.RequireCourseAccessAsync(
                _db, courseId, studentId, teacherId, isPrivilegedStaff, Context.ConnectionAborted);
            return true;
        }
        catch (Exception ex) when (ex is ForbiddenAccessException or NotFoundException)
        {
            return false;
        }
    }

    // نفس منطق CourseQuestionsController.ResolveViewerAsync بالظبط، بس معتمد على Context.User
    // بتاع الـ Hub مباشرة بدل ICurrentUserService (اللي بيعتمد على IHttpContextAccessor.HttpContext
    // اللي مش مضمون يتملى صح لكل نداء Hub متجدد على نفس الاتصال - Context.User هو المصدر الموثوق هنا)
    private async Task<(int? studentId, int? teacherId, bool isPrivilegedStaff)> ResolveViewerAsync()
    {
        var user = Context.User;
        var userIdClaim = user?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userIdClaim is null || !int.TryParse(userIdClaim, out var userId))
            return (null, null, false);

        var isPrivilegedStaff = user!.IsInRole("SuperAdmin") || user.IsInRole("Admin");

        int? studentId = user.IsInRole("Student")
            ? await _db.Students.Where(s => s.UserId == userId).Select(s => (int?)s.Id).FirstOrDefaultAsync(Context.ConnectionAborted)
            : null;

        int? teacherId = user.IsInRole("Teacher")
            ? await _db.Teachers.Where(t => t.UserId == userId).Select(t => (int?)t.Id).FirstOrDefaultAsync(Context.ConnectionAborted)
            : null;

        return (studentId, teacherId, isPrivilegedStaff);
    }
}
