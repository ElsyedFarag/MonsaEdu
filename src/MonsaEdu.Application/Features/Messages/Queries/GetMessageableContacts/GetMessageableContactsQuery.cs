using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Messages.Queries.GetMessageableContacts;

// قائمة الأشخاص اللي المستخدم الحالي يقدر يبدأ معاهم محادثة:
// - الإدارة (Admin/SuperAdmin): تقدر تراسل أي مستخدم في المنصة
// - المدرس: يقدر يراسل الإدارة + الطلاب المشتركين فعليًا في مواده
// - الطالب: يقدر يراسل الإدارة + مدرسي المواد المشترك بيها
public record GetMessageableContactsQuery(int UserId) : IRequest<List<ContactDto>>;

public record ContactDto(int UserId, string FullName, string? ProfileImageUrl, string Role);

public class GetMessageableContactsQueryHandler : IRequestHandler<GetMessageableContactsQuery, List<ContactDto>>
{
    private readonly IApplicationDbContext _db;

    public GetMessageableContactsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<ContactDto>> Handle(GetMessageableContactsQuery request, CancellationToken cancellationToken)
    {
        var myRoles = await _db.Users
            .Where(u => u.Id == request.UserId)
            .SelectMany(u => u.UserRoles.Select(ur => ur.Role.Name))
            .ToListAsync(cancellationToken);

        if (myRoles.Count == 0)
            throw new NotFoundException(nameof(User), request.UserId);

        var isAdmin = myRoles.Contains("Admin") || myRoles.Contains("SuperAdmin");

        if (isAdmin)
        {
            return await _db.Users
                .Where(u => u.Id != request.UserId)
                .Select(u => new ContactDto(
                    u.Id, u.FullName, u.ProfileImageUrl,
                    u.UserRoles.Select(ur => ur.Role.Name).FirstOrDefault() ?? ""))
                .ToListAsync(cancellationToken);
        }

        // الإدارة دايمًا متاحة للمراسلة لأي مستخدم آخر
        var admins = await _db.Users
            .Where(u => u.UserRoles.Any(ur => ur.Role.Name == "Admin" || ur.Role.Name == "SuperAdmin"))
            .Select(u => new ContactDto(u.Id, u.FullName, u.ProfileImageUrl, "Admin"))
            .ToListAsync(cancellationToken);

        List<ContactDto> peers;

        if (myRoles.Contains("Teacher"))
        {
            var teacherId = await _db.Teachers
                .Where(t => t.UserId == request.UserId)
                .Select(t => t.Id)
                .FirstOrDefaultAsync(cancellationToken);

            peers = await _db.Subscriptions
                .Where(s => s.Course.TeacherId == teacherId)
                .Select(s => s.Student.User)
                .Distinct()
                .Select(u => new ContactDto(u.Id, u.FullName, u.ProfileImageUrl, "Student"))
                .ToListAsync(cancellationToken);
        }
        else if (myRoles.Contains("Student"))
        {
            var studentId = await _db.Students
                .Where(s => s.UserId == request.UserId)
                .Select(s => s.Id)
                .FirstOrDefaultAsync(cancellationToken);

            peers = await _db.Subscriptions
                .Where(s => s.StudentId == studentId)
                .Select(s => s.Course.Teacher.User)
                .Distinct()
                .Select(u => new ContactDto(u.Id, u.FullName, u.ProfileImageUrl, "Teacher"))
                .ToListAsync(cancellationToken);
        }
        else
        {
            // ولي الأمر مثلًا: مفيش رسائل مباشرة له في وثيقة المتطلبات غير الإشعارات، بس سايبين الباب مفتوح للإدارة فقط
            peers = new List<ContactDto>();
        }

        return admins.Concat(peers)
            .GroupBy(c => c.UserId)
            .Select(g => g.First())
            .ToList();
    }
}
