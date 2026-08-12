using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.LessonQuestions.Common;

// نفس قاعدة الوصول المستخدمة في GetLessonForWatchQuery (راجعها للتفاصيل): الأدمن/السوبر أدمن
// دايمًا، المدرّس المالك للمادة دايمًا، وغير كده (طالب) لازم الدرس يكون معاينة مجانية أو يكون
// عنده اشتراك فعّال - نفس الأشخاص المسموح لهم يشوفوا الدرس هم المسموح لهم يشاركوا في نقاشه.
// لنقاش المادة العام (مش مربوط بدرس معيّن) نفس المبدأ بس من غير استثناء المعاينة المجانية،
// لأنه مش مرتبط بدرس بعينه يتحدد "مجاني" أو لأ.
public static class LessonQuestionAccess
{
    public static async Task<Lesson> RequireLessonAccessAsync(
        IApplicationDbContext db, int lessonId, int? studentId, int? teacherId, bool isPrivilegedStaff,
        CancellationToken cancellationToken)
    {
        var lesson = await db.Lessons
            .Include(l => l.Course)
            .FirstOrDefaultAsync(l => l.Id == lessonId, cancellationToken)
            ?? throw new NotFoundException(nameof(Lesson), lessonId);

        var isOwningTeacher = teacherId is not null && lesson.Course.TeacherId == teacherId;

        if (isPrivilegedStaff || isOwningTeacher || lesson.IsFreePreview)
            return lesson;

        if (!await HasActiveSubscriptionAsync(db, studentId, lesson.CourseId, cancellationToken))
            throw new ForbiddenAccessException();

        return lesson;
    }

    public static async Task<Course> RequireCourseAccessAsync(
        IApplicationDbContext db, int courseId, int? studentId, int? teacherId, bool isPrivilegedStaff,
        CancellationToken cancellationToken)
    {
        var course = await db.Courses.FirstOrDefaultAsync(c => c.Id == courseId, cancellationToken)
            ?? throw new NotFoundException(nameof(Course), courseId);

        var isOwningTeacher = teacherId is not null && course.TeacherId == teacherId;

        if (isPrivilegedStaff || isOwningTeacher)
            return course;

        if (!await HasActiveSubscriptionAsync(db, studentId, courseId, cancellationToken))
            throw new ForbiddenAccessException();

        return course;
    }

    // نفس الفحص يخدم سؤال تحت درس (بيتحقق من الدرس نفسه لو موجود، ده بيغطي حالة المعاينة
    // المجانية) أو سؤال عام على المادة (بيتحقق من المادة مباشرة) - تُستخدم في الرد/الحذف/التصويت
    // اللي بتشتغل على سؤال موجود بالفعل بغض النظر عن نطاقه
    public static async Task RequireQuestionParticipantAccessAsync(
        IApplicationDbContext db, LessonQuestion question, int? studentId, int? teacherId, bool isPrivilegedStaff,
        CancellationToken cancellationToken)
    {
        if (question.LessonId is not null)
        {
            await RequireLessonAccessAsync(db, question.LessonId.Value, studentId, teacherId, isPrivilegedStaff, cancellationToken);
            return;
        }

        await RequireCourseAccessAsync(db, question.CourseId, studentId, teacherId, isPrivilegedStaff, cancellationToken);
    }

    private static async Task<bool> HasActiveSubscriptionAsync(
        IApplicationDbContext db, int? studentId, int courseId, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        return studentId is not null && await db.Subscriptions.AnyAsync(s =>
            s.StudentId == studentId &&
            s.CourseId == courseId &&
            s.Status == SubscriptionStatus.Active &&
            s.StartDate <= now && s.EndDate >= now, cancellationToken);
    }
}
