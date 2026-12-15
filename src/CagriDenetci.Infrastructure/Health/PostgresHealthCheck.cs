using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace CagriDenetci.Infrastructure.Health;

/// <summary>
/// Postgres'e ulaşılabiliyor mu ve pgvector eklentisi kurulu mu?
/// "Bağlantı açılıyor" yetmez: ileride vektör araması yapacağımız için
/// eklenti yoksa sistemi "yarı sağlıklı" (Degraded) sayarız.
/// </summary>
internal sealed class PostgresHealthCheck(NpgsqlDataSource dataSource) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var komut = dataSource.CreateCommand(
                "SELECT extversion FROM pg_extension WHERE extname = 'vector'");
            var surum = await komut.ExecuteScalarAsync(cancellationToken);

            return surum is string s
                ? HealthCheckResult.Healthy($"pgvector {s}")
                : HealthCheckResult.Degraded("Postgres açık ama pgvector eklentisi kurulu değil");
        }
        catch (Exception ex) when (ex is NpgsqlException or TimeoutException or OperationCanceledException)
        {
            return new HealthCheckResult(context.Registration.FailureStatus, "Postgres'e ulaşılamıyor", ex);
        }
    }
}
