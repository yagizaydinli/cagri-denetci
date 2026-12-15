using System.Text.Json;
using CagriDenetci.Infrastructure;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace CagriDenetci.Api.Health;

public static class HealthEndpoints
{
    /// <summary>
    /// İki ayrı soru, iki ayrı uç nokta:
    ///  /health/live  → "Süreç ayakta mı?" Bağımlılıklara bakmaz. Hayır ise süreç yeniden başlatılır.
    ///  /health/ready → "İş kabul edebilir mi?" Postgres + Redis'e bakar. Hayır ise trafik kesilir,
    ///                  ama süreç öldürülmez (DB geçici olarak gittiyse yeniden başlatmak çözmez).
    /// </summary>
    public static IEndpointRouteBuilder MapCagriHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapHealthChecks("/health/live", new HealthCheckOptions
        {
            Predicate = _ => false,
            ResponseWriter = JsonYaz,
        });

        app.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = r => r.Tags.Contains(InfrastructureExtensions.HazirEtiketi),
            ResponseWriter = JsonYaz,
        });

        return app;
    }

    private static readonly JsonSerializerOptions JsonAyar = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    private static Task JsonYaz(HttpContext ctx, HealthReport rapor)
    {
        ctx.Response.ContentType = "application/json; charset=utf-8";
        var govde = new
        {
            durum = rapor.Status.ToString(),
            sureMs = Math.Round(rapor.TotalDuration.TotalMilliseconds, 1),
            kontroller = rapor.Entries.ToDictionary(
                e => e.Key,
                e => new
                {
                    durum = e.Value.Status.ToString(),
                    aciklama = e.Value.Description,
                    sureMs = Math.Round(e.Value.Duration.TotalMilliseconds, 1),
                    // Hatanın yalnızca mesajı; yığın izi dışarı verilmez.
                    hata = e.Value.Exception?.Message,
                }),
        };
        return ctx.Response.WriteAsync(JsonSerializer.Serialize(govde, JsonAyar));
    }
}
