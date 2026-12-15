using System.Text.Json;
using Json.Schema;

namespace CagriDenetci.Infrastructure.Sozlesme;

/// <summary>
/// Doğrulamanın 1. katmanı (sözdizimsel): JSON, şemaya uyuyor mu?
/// Eksik kriter, bilinmeyen alan, yanlış tip, geçersiz enum değeri burada yakalanır.
/// 2. katman (anlamsal) için bkz. Core'daki SonucDogrulayici.
/// </summary>
public sealed class DegerlendirmeSemasi
{
    private readonly JsonSchema _sema;

    private DegerlendirmeSemasi(string metin, JsonSchema sema)
    {
        Metin = metin;
        _sema = sema;
    }

    /// <summary>Şemanın ham metni. Adım 3'te LLM'e "response_format" olarak bu gönderilecek.</summary>
    public string Metin { get; }

    public static DegerlendirmeSemasi Yukle(string rubrikSurumu)
    {
        var kaynak = $"schemas/degerlendirme-sonucu.{rubrikSurumu}.schema.json";
        using var akis = typeof(DegerlendirmeSemasi).Assembly.GetManifestResourceStream(kaynak)
            ?? throw new InvalidOperationException($"Şema bulunamadı: {kaynak}");
        using var okuyucu = new StreamReader(akis);
        var metin = okuyucu.ReadToEnd();
        return new DegerlendirmeSemasi(metin, JsonSchema.FromText(metin));
    }

    /// <summary>Şemaya uymayan her nokta için "konum: hata" satırı döner. Boş liste = geçerli.</summary>
    public IReadOnlyList<string> Dogrula(string json)
    {
        JsonDocument belge;
        try
        {
            belge = JsonDocument.Parse(json);
        }
        catch (JsonException ex)
        {
            return [$"(kök): geçerli JSON değil: {ex.Message}"];
        }

        using var _ = belge;
        var sonuc = _sema.Evaluate(belge.RootElement, new EvaluationOptions { OutputFormat = OutputFormat.List });
        if (sonuc.IsValid)
        {
            return [];
        }

        // "properties"/"$ref"/"items" hataları yalnızca "altımda bir şey bozuk" der; asıl hata yaprakta.
        // Bu özet satırları atarız: Adım 8'de bu liste LLM'e "şunları düzelt" diye geri verilecek
        // ve gürültüsüz olması düzeltme başarısını artırır.
        return (sonuc.Details ?? [])
            .Where(d => d.Errors is { Count: > 0 })
            .SelectMany(d => d.Errors!
                .Where(e => !OzetAnahtarlari.Contains(e.Key))
                .Select(e => $"{Konum(d.InstanceLocation.ToString())}: {e.Value}"))
            .Distinct()
            .ToList();
    }

    private static readonly HashSet<string> OzetAnahtarlari = ["properties", "$ref", "items", "additionalProperties"];

    private static string Konum(string yol) => string.IsNullOrEmpty(yol) ? "(kök)" : yol;
}
