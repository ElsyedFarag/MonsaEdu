using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Admin.Queries.GetUsers;

// عرض المستخدمين مع فلترة اختيارية بالدور وحالة التفعيل والبحث بالاسم/البريد
public record GetUsersQuery(string? Role, bool? IsActive, string? Search, int Page = 1, int PageSize = 20) : IRequest<List<UserListItemDto>>;

public record UserListItemDto(int Id, string FullName, string? Email, string? Phone, bool IsActive, List<string> Roles, DateTime CreatedAt);

public class GetUsersQueryHandler : IRequestHandler<GetUsersQuery, List<UserListItemDto>>
{
    private readonly IApplicationDbContext _db;

    public GetUsersQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<UserListItemDto>> Handle(GetUsersQuery request, CancellationToken cancellationToken)
    {
        var query = _db.Users.Include(u => u.UserRoles).ThenInclude(ur => ur.Role).AsQueryable();

        if (request.IsActive.HasValue) query = query.Where(u => u.IsActive == request.IsActive);
        if (!string.IsNullOrWhiteSpace(request.Role)) query = query.Where(u => u.UserRoles.Any(ur => ur.Role.Name == request.Role));
        if (!string.IsNullOrWhiteSpace(request.Search))
            query = query.Where(u => u.FullName.Contains(request.Search) || (u.Email != null && u.Email.Contains(request.Search)));

        return await query
            .OrderByDescending(u => u.CreatedAt)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(u => new UserListItemDto(
                u.Id, u.FullName, u.Email, u.Phone, u.IsActive,
                u.UserRoles.Select(ur => ur.Role.Name).ToList(), u.CreatedAt))
            .ToListAsync(cancellationToken);
    }
}
