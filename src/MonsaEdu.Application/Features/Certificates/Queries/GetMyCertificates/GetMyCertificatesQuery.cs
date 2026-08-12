using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Certificates.Queries.GetMyCertificates;

public record GetMyCertificatesQuery(int StudentId) : IRequest<List<MyCertificateDto>>;

public record MyCertificateDto(
    int Id, int CourseId, string CourseTitle, string? CoverImageUrl, string TeacherName,
    DateTime IssuedAt, string? CertificateUrl);

public class GetMyCertificatesQueryHandler : IRequestHandler<GetMyCertificatesQuery, List<MyCertificateDto>>
{
    private readonly IApplicationDbContext _db;

    public GetMyCertificatesQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<MyCertificateDto>> Handle(GetMyCertificatesQuery request, CancellationToken cancellationToken)
    {
        return await _db.Certificates
            .Include(c => c.Course).ThenInclude(co => co.Teacher).ThenInclude(t => t.User)
            .Where(c => c.StudentId == request.StudentId)
            .OrderByDescending(c => c.IssuedAt)
            .Select(c => new MyCertificateDto(
                c.Id, c.CourseId, c.Course.Title, c.Course.CoverImageUrl, c.Course.Teacher.User.FullName,
                c.IssuedAt, c.CertificateUrl))
            .ToListAsync(cancellationToken);
    }
}
