using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Infrastructure.Persistence;

namespace MonsaEdu.Infrastructure.Services;

public class CurrentUserProfileService : ICurrentUserProfileService
{
    private readonly ICurrentUserService _currentUser;
    private readonly ApplicationDbContext _db;

    public CurrentUserProfileService(ICurrentUserService currentUser, ApplicationDbContext db)
    {
        _currentUser = currentUser;
        _db = db;
    }

    public int RequireUserId() => _currentUser.UserId ?? throw new UnauthorizedAccessException("يجب تسجيل الدخول.");

    public async Task<int> RequireTeacherIdAsync(CancellationToken cancellationToken = default)
    {
        var userId = RequireUserId();
        var teacherId = await _db.Teachers
            .Where(t => t.UserId == userId)
            .Select(t => (int?)t.Id)
            .FirstOrDefaultAsync(cancellationToken);

        return teacherId ?? throw new ForbiddenAccessException();
    }

    public async Task<int> RequireStudentIdAsync(CancellationToken cancellationToken = default)
    {
        var userId = RequireUserId();
        var studentId = await _db.Students
            .Where(s => s.UserId == userId)
            .Select(s => (int?)s.Id)
            .FirstOrDefaultAsync(cancellationToken);

        return studentId ?? throw new ForbiddenAccessException();
    }

    public async Task<int> RequireParentIdAsync(CancellationToken cancellationToken = default)
    {
        var userId = RequireUserId();
        var parentId = await _db.Parents
            .Where(p => p.UserId == userId)
            .Select(p => (int?)p.Id)
            .FirstOrDefaultAsync(cancellationToken);

        return parentId ?? throw new ForbiddenAccessException();
    }
}
