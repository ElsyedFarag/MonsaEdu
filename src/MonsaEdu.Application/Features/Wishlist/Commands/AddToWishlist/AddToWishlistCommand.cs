using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Wishlist.Commands.AddToWishlist;

// إضافة مادة لمفضلة الطالب - Idempotent (لو موجودة بالفعل، مبيحصلش خطأ ولا تكرار، بترجع من غير أي تغيير)
public record AddToWishlistCommand(int StudentId, int CourseId) : IRequest<Unit>;

public class AddToWishlistCommandHandler : IRequestHandler<AddToWishlistCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public AddToWishlistCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(AddToWishlistCommand request, CancellationToken cancellationToken)
    {
        var courseExists = await _db.Courses.AnyAsync(c => c.Id == request.CourseId, cancellationToken);
        if (!courseExists) throw new NotFoundException(nameof(Course), request.CourseId);

        var alreadyExists = await _db.WishlistItems.AnyAsync(
            w => w.StudentId == request.StudentId && w.CourseId == request.CourseId, cancellationToken);

        if (!alreadyExists)
        {
            _db.WishlistItems.Add(new WishlistItem { StudentId = request.StudentId, CourseId = request.CourseId });
            await _db.SaveChangesAsync(cancellationToken);
        }

        return Unit.Value;
    }
}
