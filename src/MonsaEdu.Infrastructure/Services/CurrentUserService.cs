using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Infrastructure.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _accessor;

    public CurrentUserService(IHttpContextAccessor accessor) => _accessor = accessor;

    public int? UserId
    {
        get
        {
            var value = _accessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
            return value is null ? null : int.Parse(value);
        }
    }

    public IReadOnlyList<string> Roles =>
        _accessor.HttpContext?.User?.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList() ?? new List<string>();
}

public class DateTimeService : IDateTime
{
    public DateTime UtcNow => DateTime.UtcNow;
}
