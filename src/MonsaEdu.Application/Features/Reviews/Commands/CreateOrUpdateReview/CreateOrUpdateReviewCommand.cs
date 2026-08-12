using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Caching;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Reviews.Commands.CreateOrUpdateReview;

// الطالب بيقيّم المادة مرة واحدة بس - لو قيّم قبل كده، الطلب ده بيعدّل التقييم القديم بدل ما يعمل واحد جديد.
// لازم يكون الطالب مشترك فعليًا في المادة عشان يقدر يقيّمها.
public record CreateOrUpdateReviewCommand(int StudentId, int CourseId, short Rating, string? Comment) : IRequest<int>, ICacheInvalidatingCommand
{
    // تقييم جديد/معدّل بيأثر على متوسط تقييم المدرس (GetFeaturedTeachersQuery) وممكن يظهر
    // في آراء الطلاب بالصفحة الرئيسية (GetFeaturedReviewsQuery) - الاتنين متخزّنين لكل Take
    // مختلف، فبنستخدم Prefix ("*") يمسحهم كلهم
    public string[] CacheKeysToInvalidate => ["home:featured-teachers:*", "home:featured-reviews:*"];
}

public class CreateOrUpdateReviewCommandValidator : AbstractValidator<CreateOrUpdateReviewCommand>
{
    public CreateOrUpdateReviewCommandValidator()
    {
        RuleFor(x => x.CourseId).GreaterThan(0);
        RuleFor(x => x.Rating).InclusiveBetween((short)1, (short)5)
            .WithMessage("التقييم لازم يكون من 1 لـ 5 نجوم.");
        RuleFor(x => x.Comment).MaximumLength(1000);
    }
}

public class CreateOrUpdateReviewCommandHandler : IRequestHandler<CreateOrUpdateReviewCommand, int>
{
    private readonly IApplicationDbContext _db;

    public CreateOrUpdateReviewCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<int> Handle(CreateOrUpdateReviewCommand request, CancellationToken cancellationToken)
    {
        var course = await _db.Courses.FirstOrDefaultAsync(c => c.Id == request.CourseId, cancellationToken)
            ?? throw new NotFoundException(nameof(Course), request.CourseId);

        var isEnrolled = await _db.Subscriptions.AnyAsync(
            s => s.StudentId == request.StudentId && s.CourseId == request.CourseId, cancellationToken);

        if (!isEnrolled)
            throw new ForbiddenAccessException();

        var existing = await _db.Reviews.FirstOrDefaultAsync(
            r => r.StudentId == request.StudentId && r.CourseId == request.CourseId, cancellationToken);

        if (existing is not null)
        {
            existing.Rating = request.Rating;
            existing.Comment = request.Comment;
            await _db.SaveChangesAsync(cancellationToken);
            return existing.Id;
        }

        var review = new Review
        {
            StudentId = request.StudentId,
            CourseId = request.CourseId,
            TeacherId = course.TeacherId,
            Rating = request.Rating,
            Comment = request.Comment
        };

        _db.Reviews.Add(review);
        await _db.SaveChangesAsync(cancellationToken);

        return review.Id;
    }
}
