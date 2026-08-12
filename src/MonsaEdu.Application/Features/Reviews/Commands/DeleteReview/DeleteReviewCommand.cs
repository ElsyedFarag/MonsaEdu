using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Caching;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Reviews.Commands.DeleteReview;

// إشراف الإدارة: حذف تقييم مسيء أو مخالف - الكونترولر بيقيّد الاستخدام لـ Admin/SuperAdmin بس
public record DeleteReviewCommand(int ReviewId) : IRequest<Unit>, ICacheInvalidatingCommand
{
    public string[] CacheKeysToInvalidate => ["home:featured-teachers:*", "home:featured-reviews:*"];
}

public class DeleteReviewCommandHandler : IRequestHandler<DeleteReviewCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public DeleteReviewCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(DeleteReviewCommand request, CancellationToken cancellationToken)
    {
        var review = await _db.Reviews.FirstOrDefaultAsync(r => r.Id == request.ReviewId, cancellationToken)
            ?? throw new NotFoundException(nameof(Review), request.ReviewId);

        _db.Reviews.Remove(review);
        await _db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
