using CagriDenetci.Core;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace CagriDenetci.Worker;

/// <summary>
/// Worker açılırken Postgres ve Redis'in hazır olup olmadığını kontrol eder.
/// Hazır değillerse artan aralıklarla (exponential backoff) yeniden dener.
/// docker compose ile birlikte açılışta Postgres birkaç saniye geç kalabilir,
/// bu yüzden ilk denemede pes etmiyoruz.
/// </summary>
internal sealed partial class AcilisKontrolu(HealthCheckService saglik, ILogger<AcilisKontrolu> log) : BackgroundService
{
    private const int MaksDeneme = 6;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var span = CagriDiagnostics.ActivitySource.StartActivity("worker.acilis-kontrolu");

        for (var deneme = 1; deneme <= MaksDeneme; deneme++)
        {
            var rapor = await saglik.CheckHealthAsync(stoppingToken);
            span?.SetTag("deneme", deneme);

            if (rapor.Status == HealthStatus.Healthy)
            {
                foreach (var (ad, sonuc) in rapor.Entries)
                {
                    Hazir(log, ad, sonuc.Description);
                }
                span?.SetTag("sonuc", "hazir");
                return;
            }

            var bekleme = TimeSpan.FromSeconds(Math.Pow(2, deneme)); // 2, 4, 8, 16... sn
            HazirDegil(log, deneme, MaksDeneme, rapor.Status, bekleme.TotalSeconds);
            await Task.Delay(bekleme, stoppingToken);
        }

        span?.SetTag("sonuc", "basarisiz");
        Basarisiz(log, MaksDeneme);
    }

    // Kaynak üretimli (source-generated) log metotları: hızlıdır ve alanlar yapılandırılmış olarak saklanır.
    [LoggerMessage(Level = LogLevel.Information, Message = "Bağımlılık hazır: {Ad} ({Aciklama})")]
    private static partial void Hazir(ILogger log, string ad, string? aciklama);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Bağımlılıklar hazır değil (deneme {Deneme}/{Maks}, durum {Durum}); {Saniye} sn sonra tekrar denenecek")]
    private static partial void HazirDegil(ILogger log, int deneme, int maks, HealthStatus durum, double saniye);

    [LoggerMessage(Level = LogLevel.Error, Message = "Bağımlılıklar {Maks} denemede hazır olmadı; Worker iş almayacak")]
    private static partial void Basarisiz(ILogger log, int maks);
}
