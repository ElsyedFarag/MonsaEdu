using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Common.Interfaces;

public interface IJwtService
{
    string GenerateAccessToken(User user, IList<string> roles, IList<string> permissions);
    string GenerateRefreshToken();
    string HashRefreshToken(string rawToken);
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public interface ICurrentUserService
{
    int? UserId { get; }
    IReadOnlyList<string> Roles { get; }
}

public interface IDateTime
{
    DateTime UtcNow { get; }
}
