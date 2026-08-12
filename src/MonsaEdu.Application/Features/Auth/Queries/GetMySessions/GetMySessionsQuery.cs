using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Auth.Queries.GetMySessions;

// قائمة الجلسات/الأجهزة النشطة للمستخدم الحالي - بتجمّع كل صفوف RefreshToken بنفس SessionId
// كـ"جلسة واحدة" (راجع تعليق RefreshToken.SessionId وRefreshTokenFactory) وبترجع بس الجلسات
// اللي لسه صالحة فعلاً (فيها صف واحد ع الأقل غير ملغي ومش منتهي الصلاحية)
public record GetMySessionsQuery(int UserId, string? CurrentRefreshToken) : IRequest<List<SessionDto>>;

public record SessionDto(Guid SessionId, string? DeviceInfo, string? IpAddress, DateTime LoginAt, DateTime LastActiveAt, bool IsCurrentSession);

public class GetMySessionsQueryHandler : IRequestHandler<GetMySessionsQuery, List<SessionDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly IJwtService _jwt;

    public GetMySessionsQueryHandler(IApplicationDbContext db, IJwtService jwt)
    {
        _db = db;
        _jwt = jwt;
    }

    public async Task<List<SessionDto>> Handle(GetMySessionsQuery request, CancellationToken cancellationToken)
    {
        var tokens = await _db.RefreshTokens
            .Where(t => t.UserId == request.UserId)
            .ToListAsync(cancellationToken);

        var currentHash = string.IsNullOrEmpty(request.CurrentRefreshToken) ? null : _jwt.HashRefreshToken(request.CurrentRefreshToken);
        var currentSessionId = tokens.FirstOrDefault(t => t.Token == currentHash)?.SessionId;

        var now = DateTime.UtcNow;

        return tokens
            .GroupBy(t => t.SessionId)
            .Where(g => g.Any(t => !t.IsRevoked && t.ExpiresAt > now))
            .Select(g =>
            {
                var latest = g.OrderByDescending(t => t.CreatedAt).First();
                return new SessionDto(g.Key, latest.DeviceInfo, latest.IpAddress, g.Min(t => t.CreatedAt), latest.CreatedAt, g.Key == currentSessionId);
            })
            .OrderByDescending(s => s.LastActiveAt)
            .ToList();
    }
}
