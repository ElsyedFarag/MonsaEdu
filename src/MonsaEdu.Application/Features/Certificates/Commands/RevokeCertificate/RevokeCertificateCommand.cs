using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Certificates.Commands.RevokeCertificate;

public record RevokeCertificateCommand(int CertificateId, int TeacherId) : IRequest<Unit>;

public class RevokeCertificateCommandHandler : IRequestHandler<RevokeCertificateCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public RevokeCertificateCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(RevokeCertificateCommand request, CancellationToken cancellationToken)
    {
        var certificate = await _db.Certificates.Include(c => c.Course)
            .FirstOrDefaultAsync(c => c.Id == request.CertificateId, cancellationToken)
            ?? throw new NotFoundException(nameof(Certificate), request.CertificateId);

        if (certificate.Course.TeacherId != request.TeacherId)
            throw new ForbiddenAccessException();

        _db.Certificates.Remove(certificate);
        await _db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
