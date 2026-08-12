using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Wishlist.Commands.RemoveFromWishlist;

// إزالة مادة من مفضلة الطالب - Idempotent برضو (لو مش موجودة أصلًا، مبيحصلش خطأ)
public record RemoveFromWishlistCommand(int StudentId, int CourseId) : IRequest<Unit>;

public class RemoveFromWishlistCommandHandler : IRequestHandler<RemoveFromWishlistCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public RemoveFromWishlistCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(RemoveFromWishlistCommand request, CancellationToken cancellationToken)
    {
        var item = await _db.WishlistItems.FirstOrDefaultAsync(
            w => w.StudentId == request.StudentId && w.CourseId == request.CourseId, cancellationToken);

        if (item is not null)
        {
            _db.WishlistItems.Remove(item);
            await _db.SaveChangesAsync(cancellationToken);
        }

        return Unit.Value;
    }
}
