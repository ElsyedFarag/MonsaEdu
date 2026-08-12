using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Certificates.Queries.GetCourseCertificates;

// عرض المدرس لشهادات مادته: مين اخد شهادة فعلًا، ومين مشترك ولسه ماخدش عشان يقدر يصدرها له
public record GetCourseCertificatesQuery(int CourseId, int TeacherId) : IRequest<CourseCertificatesDto>;

public record IssuedCertificateDto(int Id, int StudentId, string StudentName, DateTime IssuedAt, string? CertificateUrl);
public record EligibleStudentDto(int StudentId, string StudentName);
public record CourseCertificatesDto(List<IssuedCertificateDto> Issued, List<EligibleStudentDto> EligibleStudents);

public class GetCourseCertificatesQueryHandler : IRequestHandler<GetCourseCertificatesQuery, CourseCertificatesDto>
{
    private readonly IApplicationDbContext _db;

    public GetCourseCertificatesQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<CourseCertificatesDto> Handle(GetCourseCertificatesQuery request, CancellationToken cancellationToken)
    {
        var courseOwnedByTeacher = await _db.Courses
            .AnyAsync(c => c.Id == request.CourseId && c.TeacherId == request.TeacherId, cancellationToken);
        if (!courseOwnedByTeacher)
            throw new ForbiddenAccessException();

        var issued = await _db.Certificates
            .Include(c => c.Student).ThenInclude(s => s.User)
            .Where(c => c.CourseId == request.CourseId)
            .OrderByDescending(c => c.IssuedAt)
            .Select(c => new IssuedCertificateDto(c.Id, c.StudentId, c.Student.User.FullName, c.IssuedAt, c.CertificateUrl))
            .ToListAsync(cancellationToken);

        var issuedStudentIds = issued.Select(i => i.StudentId).ToHashSet();

        var eligibleStudents = await _db.Subscriptions
            .Where(s => s.CourseId == request.CourseId)
            .Select(s => s.Student)
            .Distinct()
            .Select(s => new EligibleStudentDto(s.Id, s.User.FullName))
            .ToListAsync(cancellationToken);

        return new CourseCertificatesDto(
            issued,
            eligibleStudents.Where(s => !issuedStudentIds.Contains(s.StudentId)).ToList());
    }
}
