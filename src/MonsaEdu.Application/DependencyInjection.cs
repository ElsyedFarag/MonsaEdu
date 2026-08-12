using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using MonsaEdu.Application.Common.Behaviours;

namespace MonsaEdu.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehaviour<,>));

        // كاش موزّع (Redis/الذاكرة): راجع MonsaEdu.Application.Common.Caching وMonsaEdu.Infrastructure.Caching.
        // CachingBehaviour بيتعامل بس مع Queries بتطبّق ICacheableQuery، وCacheInvalidationBehaviour
        // بيتعامل بس مع Commands بتطبّق ICacheInvalidatingCommand - شفافين تمامًا لأي حاجة تانية.
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(CachingBehaviour<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(CacheInvalidationBehaviour<,>));

        return services;
    }
}
