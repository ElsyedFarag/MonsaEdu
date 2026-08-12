using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Caching;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Admin.Commands.UpsertPaymentMethodSetting;

public record UpsertPaymentMethodSettingCommand(PaymentMethod Method, bool IsEnabled, string? DisplayNameAr, string? Instructions) : IRequest<Unit>, ICacheInvalidatingCommand
{
    public string[] CacheKeysToInvalidate => ["lookups:payment-methods:enabled"];
}

public class UpsertPaymentMethodSettingCommandValidator : AbstractValidator<UpsertPaymentMethodSettingCommand>
{
    public UpsertPaymentMethodSettingCommandValidator()
    {
        RuleFor(x => x.DisplayNameAr).MaximumLength(100);
        RuleFor(x => x.Instructions).MaximumLength(500);
    }
}

public class UpsertPaymentMethodSettingCommandHandler : IRequestHandler<UpsertPaymentMethodSettingCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public UpsertPaymentMethodSettingCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(UpsertPaymentMethodSettingCommand request, CancellationToken cancellationToken)
    {
        var setting = await _db.PaymentMethodSettings.FirstOrDefaultAsync(s => s.Method == request.Method, cancellationToken);

        if (setting is null)
        {
            setting = new PaymentMethodSetting { Method = request.Method };
            _db.PaymentMethodSettings.Add(setting);
        }

        setting.IsEnabled = request.IsEnabled;
        setting.DisplayNameAr = request.DisplayNameAr;
        setting.Instructions = request.Instructions;

        await _db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
