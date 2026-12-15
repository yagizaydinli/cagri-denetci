using CagriDenetci.Infrastructure;
using CagriDenetci.Infrastructure.Observability;
using CagriDenetci.Worker;

var builder = Host.CreateApplicationBuilder(args);

builder.AddCagriTelemetry("cagri-worker");
builder.AddCagriInfrastructure();

// Şimdilik tek görevi: açılışta bağımlılıkları kontrol etmek.
// Adım 11'de Redis Stream'den iş çeken dinleyici buraya eklenecek.
builder.Services.AddHostedService<AcilisKontrolu>();

var host = builder.Build();
host.Run();
