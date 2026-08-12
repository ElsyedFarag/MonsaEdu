using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Courses.Commands.DeleteCourse;

public record DeleteCourseCommand(int CourseId, int TeacherId) : IRequest<Unit>;

public class DeleteCourseCommandHandler : IRequestHandler<DeleteCourseCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public DeleteCourseCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(DeleteCourseCommand request, CancellationToken cancellationToken)
    {
        var course = await _db.Courses.FirstOrDefaultAsync(c => c.Id == request.CourseId, cancellationToken)
            ?? throw new NotFoundException(nameof(Course), request.CourseId);

        if (course.TeacherId != request.TeacherId)
            throw new ForbiddenAccessException();

        // منع الحذف لو فيه طلاب مشتركين فعليًا في المادة عشان محدش يفقد وصوله لمحتوى دفع فيه
        var hasSubscriptions = await _db.Subscriptions.AnyAsync(s => s.CourseId == request.CourseId, cancellationToken);
        if (hasSubscriptions)
            throw new ConflictException("لا يمكن حذف المادة لوجود طلاب مشتركين فيها. تقدر تلغي نشرها بدل الحذف.");

        // الحذف حذف ناعم (راجع ISoftDeletable في BaseEntity.cs) - ده بيمنع الـ Cascade التلقائي على مستوى
        // قاعدة البيانات اللي كان بيحصل مع الحذف الفعلي، فبنحذف كل محتوى المادة التابع صراحةً هنا
        // (بنفس الطريقة - حذف ناعم) عشان محدش يفضل يقدر يوصله بعد حذف المادة نفسها. لازم كل كيان
        // جديد بيرتبط بـ CourseId مباشرة (ومش عن طريق join مع Course) يتضاف هنا لو المستقبل جاب واحد.
        var lessons = await _db.Lessons.Where(l => l.CourseId == request.CourseId).ToListAsync(cancellationToken);
        _db.Lessons.RemoveRange(lessons);

        var exams = await _db.Exams.Where(e => e.CourseId == request.CourseId).ToListAsync(cancellationToken);
        _db.Exams.RemoveRange(exams);

        var assignments = await _db.Assignments.Where(a => a.CourseId == request.CourseId).ToListAsync(cancellationToken);
        _db.Assignments.RemoveRange(assignments);

        var liveSessions = await _db.LiveSessions.Where(ls => ls.CourseId == request.CourseId).ToListAsync(cancellationToken);
        _db.LiveSessions.RemoveRange(liveSessions);

        _db.Courses.Remove(course);
        await _db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
