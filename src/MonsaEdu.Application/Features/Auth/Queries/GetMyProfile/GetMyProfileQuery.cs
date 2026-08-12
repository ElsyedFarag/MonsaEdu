using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Auth.Queries.GetMyProfile;

// بيانات الملف الشخصي للمستخدم الحالي (بيُستخدم في صفحة "الملف الشخصي" بكل اللوحات)
public record GetMyProfileQuery(int UserId) : IRequest<MyProfileDto>;

public record MyProfileDto(
    int UserId,
    string FullName,
    string? Email,
    string? Phone,
    string? ProfileImageUrl,
    bool IsEmailVerified,
    bool IsPhoneVerified,
    List<string> Roles
);

public class GetMyProfileQueryHandler : IRequestHandler<GetMyProfileQuery, MyProfileDto>
{
    private readonly IApplicationDbContext _db;

    public GetMyProfileQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<MyProfileDto> Handle(GetMyProfileQuery request, CancellationToken cancellationToken)
    {
        var user = await _db.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken)
            ?? throw new NotFoundException(nameof(User), request.UserId);

        return new MyProfileDto(
            user.Id, user.FullName, user.Email, user.Phone, user.ProfileImageUrl,
            user.IsEmailVerified, user.IsPhoneVerified,
            user.UserRoles.Select(ur => ur.Role.Name).ToList());
    }
}
