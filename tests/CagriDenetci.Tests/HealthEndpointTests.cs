using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CagriDenetci.Tests;

public sealed class HealthEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Live_bagimliliklara_bakmadan_200_doner()
    {
        // Redis'i bilerek ulaşılamaz bir porta yönlendiriyoruz: live yine 200 dönmeli.
        using var client = Uygulama(redis: "localhost:1").CreateClient();

        var yanit = await client.GetAsync(new Uri("/health/live", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, yanit.StatusCode);
    }

    [Fact]
    public async Task Ready_redis_yoksa_503_ve_redis_unhealthy_doner()
    {
        using var client = Uygulama(redis: "localhost:1").CreateClient();

        var yanit = await client.GetAsync(new Uri("/health/ready", UriKind.Relative));
        using var json = JsonDocument.Parse(await yanit.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.ServiceUnavailable, yanit.StatusCode);
        Assert.Equal("Unhealthy", json.RootElement.GetProperty("kontroller").GetProperty("redis").GetProperty("durum").GetString());
    }

    // Entegrasyon testi: docker compose up -d çalışıyor olmalı.
    [Fact]
    [Trait("Kategori", "Entegrasyon")]
    public async Task Ready_altyapi_ayaktayken_200_ve_pgvector_doner()
    {
        using var client = Uygulama().CreateClient();

        var yanit = await client.GetAsync(new Uri("/health/ready", UriKind.Relative));
        var govde = await yanit.Content.ReadAsStringAsync();

        Assert.True(yanit.StatusCode == HttpStatusCode.OK, govde);
        Assert.Contains("pgvector", govde, StringComparison.Ordinal);
    }

    private WebApplicationFactory<Program> Uygulama(string? redis = null) =>
        factory.WithWebHostBuilder(b =>
        {
            b.UseSetting("OTEL_EXPORTER_OTLP_ENDPOINT", "");  // testte telemetri dışarı gitmesin
            if (redis is not null)
            {
                b.UseSetting("ConnectionStrings:Redis", redis);
            }
        });
}
