using CagriDenetci.Infrastructure.Health;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;
using StackExchange.Redis;

namespace CagriDenetci.Infrastructure;

public static class InfrastructureExtensions
{
    /// <summary>"ready" etiketli kontroller: uygulama iş kabul etmeye hazır mı?</summary>
    public const string HazirEtiketi = "ready";

    /// <summary>
    /// Postgres ve Redis bağlantılarını DI'a ekler, her birine sağlık kontrolü bağlar.
    /// Bağlantı cümlesi eksikse uygulama hemen, anlaşılır bir hatayla durur (fail fast):
    /// eksik ayarı ilk istekte değil, açılışta görmek isteriz.
    /// </summary>
    public static IHostApplicationBuilder AddCagriInfrastructure(this IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var postgres = GerekliBaglanti(builder.Configuration, "Postgres");
        var redis = GerekliBaglanti(builder.Configuration, "Redis");

        // NpgsqlDataSource: bağlantı havuzunu yöneten tek nesne, uygulama boyunca bir tane.
        builder.Services.AddSingleton(_ => new NpgsqlDataSourceBuilder(postgres).Build());

        // Redis bağlantısı da tek ve paylaşımlı olmalı (her istekte yeni bağlantı açılmaz).
        // Fabrika ile kaydedildiği için ilk ihtiyaç anında bağlanır.
        builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
        {
            var opsiyon = ConfigurationOptions.Parse(redis);
            opsiyon.AbortOnConnectFail = false; // Redis geç açılırsa çökme, arkada yeniden dene
            opsiyon.ConnectTimeout = 2000;
            return ConnectionMultiplexer.Connect(opsiyon);
        });

        builder.Services.AddHealthChecks()
            .AddCheck<PostgresHealthCheck>("postgres", tags: [HazirEtiketi], timeout: TimeSpan.FromSeconds(3))
            .AddCheck<RedisHealthCheck>("redis", tags: [HazirEtiketi], timeout: TimeSpan.FromSeconds(3));

        return builder;
    }

    private static string GerekliBaglanti(IConfiguration config, string ad) =>
        config.GetConnectionString(ad) is { Length: > 0 } deger
            ? deger
            : throw new InvalidOperationException(
                $"ConnectionStrings:{ad} tanımlı değil. appsettings.Development.json veya ortam değişkeni " +
                $"(ConnectionStrings__{ad}) ile verin.");
}
