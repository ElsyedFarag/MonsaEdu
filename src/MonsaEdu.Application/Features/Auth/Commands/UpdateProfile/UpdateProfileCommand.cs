using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Auth.Commands.UpdateProfile;

// تعديل الاسم وصورة الملف الشخصي فقط. تعديل البريد/الهاتف متعمد إنه مش هنا
// لأنه محتاج إعادة تحقق (OTP) عشان محدش يقدر يستولي على حساب بتغيير بيانات التواصل من غير تأكيد.
public record UpdateProfileCommand(int UserId, string FullName, string? ProfileImageUrl) : IRequest<Unit>;

public class UpdateProfileCommandValidator : AbstractValidator<UpdateProfileCommand>
{
    public UpdateProfileCommandValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(150);
    }
}

public class UpdateProfileCommandHandler : IRequestHandler<UpdateProfileCommand, Unit>
{
    private readonly IApplicationDbContext _db;
    private readonly IFileStorageService _storage;

    public UpdateProfileCommandHandler(IApplicationDbContext db, IFileStorageService storage)
    {
        _db = db;
        _storage = storage;
    }

    public async Task<Unit> Handle(UpdateProfileCommand request, CancellationToken cancellationToken)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken)
            ?? throw new NotFoundException(nameof(User), request.UserId);

        // لو صورة البروفايل اتغيّرت، لازم نحذف القديمة من التخزين - نفس السبب في UpdateCourseCommand
        var oldProfileImageUrl = user.ProfileImageUrl;
        var profileImageChanged = oldProfileImageUrl != request.ProfileImageUrl;

        user.FullName = request.FullName;
        user.ProfileImageUrl = request.ProfileImageUrl;

        await _db.SaveChangesAsync(cancellationToken);

        if (profileImageChanged && !string.IsNullOrWhiteSpace(oldProfileImageUrl))
            await _storage.DeleteAsync(oldProfileImageUrl, cancellationToken);

        return Unit.Value;
    }
}
