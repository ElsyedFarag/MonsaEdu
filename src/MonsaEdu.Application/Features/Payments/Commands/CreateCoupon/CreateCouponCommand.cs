using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Payments.Commands.CreateCoupon;

public record CreateCouponCommand(
    string Code,
    DiscountType DiscountType,
    decimal DiscountValue,
    int? CourseId,
    int? MaxUsage,
    DateTime? ExpiryDate
) : IRequest<int>;

public class CreateCouponCommandValidator : AbstractValidator<CreateCouponCommand>
{
    public CreateCouponCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.DiscountValue).GreaterThan(0);
        RuleFor(x => x.DiscountValue).LessThanOrEqualTo(100).When(x => x.DiscountType == DiscountType.Percentage)
            .WithMessage("نسبة الخصم لا يمكن أن تتجاوز 100%.");
    }
}

public class CreateCouponCommandHandler : IRequestHandler<CreateCouponCommand, int>
{
    private readonly IApplicationDbContext _db;

    public CreateCouponCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<int> Handle(CreateCouponCommand request, CancellationToken cancellationToken)
    {
        var exists = await _db.Coupons.AnyAsync(c => c.Code == request.Code, cancellationToken);
        if (exists) throw new ConflictException("يوجد كوبون بنفس الكود بالفعل.");

        var coupon = new Coupon
        {
            Code = request.Code,
            DiscountType = request.DiscountType,
            DiscountValue = request.DiscountValue,
            CourseId = request.CourseId,
            MaxUsage = request.MaxUsage,
            ExpiryDate = request.ExpiryDate,
            IsActive = true
        };

        _db.Coupons.Add(coupon);
        await _db.SaveChangesAsync(cancellationToken);

        return coupon.Id;
    }
}
