using CagriDenetci.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;
using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace CagriDenetci.Infrastructure.Observability;

public static class TelemetryExtensions
{
    /// <summary>
    /// Log, trace ve metrikleri OpenTelemetry'ye bağlar. Api ve Worker aynı ayarı kullanır.
    /// Böylece bir çağrının API'ye girişinden Worker'daki LLM çağrısına kadar
    /// tüm yolculuğu tek bir panelde (Aspire Dashboard) görülebilir.
    /// </summary>
    public static IOpenTelemetryBuilder AddCagriTelemetry(this IHostApplicationBuilder builder, string servisAdi)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Logging.AddOpenTelemetry(log =>
        {
            log.IncludeFormattedMessage = true;
            log.IncludeScopes = true;
        });

        var otel = builder.Services.AddOpenTelemetry()
            .ConfigureResource(r => r.AddService(servisAdi))
            .WithTracing(t => t
                .AddSource(CagriDiagnostics.Ad)
                .AddHttpClientInstrumentation()   // LLM/STT API çağrıları HTTP üzerinden gider
                .AddNpgsql())                     // SQL sorguları
            .WithMetrics(m => m
                .AddMeter(CagriDiagnostics.Ad)
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation());

        // Panel adresi tanımlıysa veriyi oraya gönder. Tanımlı değilse (ör. testlerde)
        // telemetri üretilir ama dışarı gönderilmez.
        var endpoint = builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"];
        if (!string.IsNullOrWhiteSpace(endpoint))
        {
            otel.UseOtlpExporter(OtlpExportProtocol.Grpc, new Uri(endpoint));
        }

        return otel;
    }
}
