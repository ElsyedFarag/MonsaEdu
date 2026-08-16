using Microsoft.Extensions.Diagnostics.HealthChecks;
using MonsaEdu.Infrastructure.Persistence;

namespace MonsaEdu.Api.Health;

/// <summary>
/// فحص صحة بسيط بيتأكد إن الاتصال بقاعدة البيانات شغال فعليًا (CanConnectAsync)، مش مجرد إن الـ API
/// نفسه رد على الطلب. ده بيفرق فعليًا في الإنتاج: لو SQL Server واقعة أو الشبكة بينهم مقطوعة، الـ API
/// لسه ممكن يرد على /health بسرعة (الـ process نفسه شغال) لكن أي طلب حقيقي فيه بيانات هيفشل - فبنبني
/// الفحص ده عشان أي Load Balancer/Orchestrator (Kubernetes، Docker Swarm...) يقدر يوقف توجيه Traffic
/// للـ instance ده تلقائيًا بدل ما يفضل يرجّع أخطاء 500 للمستخدمين.
/// </summary>
public sealed class DatabaseHealthCheck(ApplicationDbContext dbContext) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var canConnect = await dbContext.Database.CanConnectAsync(cancellationToken);
            return canConnect
                ? HealthCheckResult.Healthy("قاعدة البيانات متصلة")
                : HealthCheckResult.Unhealthy("مش قادر يتصل بقاعدة البيانات");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("استثناء أثناء فحص الاتصال بقاعدة البيانات", ex);
        }
    }
}
