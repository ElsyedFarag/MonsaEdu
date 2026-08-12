using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Messages.Commands.StartConversation;

// بيبدأ محادثة مع مستخدم تاني، أو بيرجّع رقم المحادثة الموجودة بالفعل بينهم لو أصلاً اتبدأت قبل كده.
// العلاقات المسموحة (حسب وثيقة المتطلبات): أي حد ↔ الإدارة، وطالب ↔ مدرس (لو بينهم اشتراك فعلي في مادة)
public record StartConversationCommand(int CurrentUserId, int TargetUserId) : IRequest<int>;

public class StartConversationCommandValidator : AbstractValidator<StartConversationCommand>
{
    public StartConversationCommandValidator()
    {
        RuleFor(x => x.TargetUserId).GreaterThan(0);
        RuleFor(x => x)
            .Must(x => x.CurrentUserId != x.TargetUserId)
            .WithMessage("لا يمكن بدء محادثة مع نفسك.");
    }
}

public class StartConversationCommandHandler : IRequestHandler<StartConversationCommand, int>
{
    private readonly IApplicationDbContext _db;

    public StartConversationCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<int> Handle(StartConversationCommand request, CancellationToken cancellationToken)
    {
        var targetExists = await _db.Users.AnyAsync(u => u.Id == request.TargetUserId, cancellationToken);
        if (!targetExists)
            throw new NotFoundException(nameof(User), request.TargetUserId);

        var existing = await _db.Conversations.FirstOrDefaultAsync(c =>
            (c.User1Id == request.CurrentUserId && c.User2Id == request.TargetUserId) ||
            (c.User1Id == request.TargetUserId && c.User2Id == request.CurrentUserId), cancellationToken);

        if (existing is not null)
            return existing.Id;

        if (!await CanMessageAsync(request.CurrentUserId, request.TargetUserId, cancellationToken))
            throw new ForbiddenAccessException();

        var conversation = new Conversation { User1Id = request.CurrentUserId, User2Id = request.TargetUserId };
        _db.Conversations.Add(conversation);
        await _db.SaveChangesAsync(cancellationToken);

        return conversation.Id;
    }

    // مسموح لو أحد الطرفين إدارة (Admin/SuperAdmin)، أو لو فيه اشتراك فعلي يربط طالب بمدرس مادته
    private async Task<bool> CanMessageAsync(int userAId, int userBId, CancellationToken cancellationToken)
    {
        var eitherIsAdmin = await _db.Users
            .Where(u => u.Id == userAId || u.Id == userBId)
            .AnyAsync(u => u.UserRoles.Any(ur => ur.Role.Name == "Admin" || ur.Role.Name == "SuperAdmin"), cancellationToken);

        if (eitherIsAdmin) return true;

        return await _db.Subscriptions.AnyAsync(s =>
            (s.Student.UserId == userAId && s.Course.Teacher.UserId == userBId) ||
            (s.Student.UserId == userBId && s.Course.Teacher.UserId == userAId), cancellationToken);
    }
}
