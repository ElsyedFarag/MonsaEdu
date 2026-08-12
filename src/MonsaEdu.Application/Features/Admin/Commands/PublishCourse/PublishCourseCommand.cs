using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Admin.Commands.PublishCourse;

// موافقة الإدارة على نشر المادة عشان تظهر للطلاب (مراجعة محتوى قبل النشر)
public record PublishCourseCommand(int CourseId, bool Publish) : IRequest<Unit>;

public class PublishCourseCommandHandler : IRequestHandler<PublishCourseCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public PublishCourseCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(PublishCourseCommand request, CancellationToken cancellationToken)
    {
        var course = await _db.Courses.FirstOrDefaultAsync(c => c.Id == request.CourseId, cancellationToken)
            ?? throw new NotFoundException(nameof(Course), request.CourseId);

        course.IsPublished = request.Publish;
        await _db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
