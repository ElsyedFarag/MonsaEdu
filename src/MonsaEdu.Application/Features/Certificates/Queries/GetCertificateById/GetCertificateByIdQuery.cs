using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Certificates.Queries.GetCertificateById;

// صفحة تحقق عامة: أي حد عنده رقم/رابط الشهادة يقدر يتأكد إنها حقيقية وصادرة فعلًا من المنصة
public record GetCertificateByIdQuery(int CertificateId) : IRequest<CertificateVerificationDto>;

public record CertificateVerificationDto(
    int Id, string StudentName, string CourseTitle, string TeacherName, DateTime IssuedAt, string? CertificateUrl);

public class GetCertificateByIdQueryHandler : IRequestHandler<GetCertificateByIdQuery, CertificateVerificationDto>
{
    private readonly IApplicationDbContext _db;

    public GetCertificateByIdQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<CertificateVerificationDto> Handle(GetCertificateByIdQuery request, CancellationToken cancellationToken)
    {
        var certificate = await _db.Certificates
            .Include(c => c.Student).ThenInclude(s => s.User)
            .Include(c => c.Course).ThenInclude(co => co.Teacher).ThenInclude(t => t.User)
            .FirstOrDefaultAsync(c => c.Id == request.CertificateId, cancellationToken)
            ?? throw new NotFoundException(nameof(Certificate), request.CertificateId);

        return new CertificateVerificationDto(
            certificate.Id, certificate.Student.User.FullName, certificate.Course.Title,
            certificate.Course.Teacher.User.FullName, certificate.IssuedAt, certificate.CertificateUrl);
    }
}
