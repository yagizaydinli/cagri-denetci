using CagriDenetci.Api.Health;
using CagriDenetci.Infrastructure;
using CagriDenetci.Infrastructure.Observability;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

var builder = WebApplication.CreateBuilder(args);

builder.AddCagriTelemetry("cagri-api")
    .WithTracing(t => t.AddAspNetCoreInstrumentation(o =>
        // Sağlık kontrolleri saniyede bir çağrılabilir; panelde gürültü yapmasın.
        o.Filter = ctx => !ctx.Request.Path.StartsWithSegments("/health")))
    .WithMetrics(m => m.AddAspNetCoreInstrumentation());

builder.AddCagriInfrastructure();

// Hatalar her zaman RFC 9457 "problem details" JSON'u olarak döner, yığın izi (stack trace) sızmaz.
builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapCagriHealthEndpoints();

app.MapGet("/", () => Results.Ok(new { servis = "cagri-denetci-api", durum = "çalışıyor" }));

app.Run();

// Entegrasyon testlerinin (WebApplicationFactory) bu sınıfa erişebilmesi için.
public partial class Program;
