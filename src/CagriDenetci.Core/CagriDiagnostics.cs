using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace CagriDenetci.Core;

/// <summary>
/// Uygulamanın kendi telemetri kaynakları. .NET'in yerleşik System.Diagnostics
/// tiplerini kullanır, OpenTelemetry paketine bağımlı değildir.
/// İleride her işlem adımı (STT, maskeleme, değerlendirme) burada bir "span" açacak.
/// LLM çağrılarının token ve maliyet metrikleri de buradaki Meter'dan yayınlanacak.
/// </summary>
public static class CagriDiagnostics
{
    public const string Ad = "CagriDenetci";

    public static readonly ActivitySource ActivitySource = new(Ad);

    public static readonly Meter Meter = new(Ad);
}
