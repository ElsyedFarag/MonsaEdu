using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Caching;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Reviews.Commands.DeleteMyReview;

// حذف الطالب لتقييمه الخاص بنفسه (مختلف عن DeleteReviewCommand اللي مخصص لإشراف الإدارة على أي تقييم)
public record DeleteMyReviewCommand(int StudentId, int CourseId) : IRequest<Unit>, ICacheInvalidatingCommand
{
    public string[] CacheKeysToInvalidate => ["home:featured-teachers:*", "home:featured-reviews:*"];
}

public class DeleteMyReviewCommandHandler : IRequestHandler<DeleteMyReviewCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public DeleteMyReviewCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(DeleteMyReviewCommand request, CancellationToken cancellationToken)
    {
        var review = await _db.Reviews.FirstOrDefaultAsync(
            r => r.StudentId == request.StudentId && r.CourseId == request.CourseId, cancellationToken)
            ?? throw new NotFoundException(nameof(Review), request.CourseId);

        _db.Reviews.Remove(review);
        await _db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
