using Microsoft.Extensions.Diagnostics.HealthChecks;
using StackExchange.Redis;

namespace CagriDenetci.Infrastructure.Health;

/// <summary>Redis'e PING atar, gidiş-dönüş süresini rapora yazar.</summary>
internal sealed class RedisHealthCheck(IConnectionMultiplexer redis) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            var sure = await redis.GetDatabase().PingAsync();
            return HealthCheckResult.Healthy($"ping {sure.TotalMilliseconds:F1} ms");
        }
        catch (Exception ex) when (ex is RedisException or TimeoutException)
        {
            return new HealthCheckResult(context.Registration.FailureStatus, "Redis'e ulaşılamıyor", ex);
        }
    }
}
