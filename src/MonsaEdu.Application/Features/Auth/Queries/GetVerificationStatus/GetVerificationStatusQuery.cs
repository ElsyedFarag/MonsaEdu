using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Auth.Queries.GetVerificationStatus;

public record GetVerificationStatusQuery(int UserId) : IRequest<VerificationStatusDto>;

public record VerificationStatusDto(bool HasEmail, bool IsEmailVerified, bool HasPhone, bool IsPhoneVerified);

public class GetVerificationStatusQueryHandler : IRequestHandler<GetVerificationStatusQuery, VerificationStatusDto>
{
    private readonly IApplicationDbContext _db;

    public GetVerificationStatusQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<VerificationStatusDto> Handle(GetVerificationStatusQuery request, CancellationToken cancellationToken)
    {
        var user = await _db.Users.FindAsync(new object[] { request.UserId }, cancellationToken)
            ?? throw new NotFoundException(nameof(User), request.UserId);

        return new VerificationStatusDto(
            !string.IsNullOrEmpty(user.Email), user.IsEmailVerified,
            !string.IsNullOrEmpty(user.Phone), user.IsPhoneVerified);
    }
}
