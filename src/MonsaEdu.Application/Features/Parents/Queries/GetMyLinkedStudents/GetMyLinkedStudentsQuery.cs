using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Parents.Queries.GetMyLinkedStudents;

public record GetMyLinkedStudentsQuery(int ParentId) : IRequest<List<LinkedStudentDto>>;

public record LinkedStudentDto(int StudentId, string StudentName, string GradeName, LinkStatus Status);

public class GetMyLinkedStudentsQueryHandler : IRequestHandler<GetMyLinkedStudentsQuery, List<LinkedStudentDto>>
{
    private readonly IApplicationDbContext _db;

    public GetMyLinkedStudentsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<LinkedStudentDto>> Handle(GetMyLinkedStudentsQuery request, CancellationToken cancellationToken)
    {
        return await _db.ParentStudentLinks
            .Include(l => l.Student).ThenInclude(s => s.User)
            .Include(l => l.Student).ThenInclude(s => s.Grade)
            .Where(l => l.ParentId == request.ParentId)
            .Select(l => new LinkedStudentDto(l.StudentId, l.Student.User.FullName, l.Student.Grade.Name, l.Status))
            .ToListAsync(cancellationToken);
    }
}
