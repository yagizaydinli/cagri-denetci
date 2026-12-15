using System.Text.Json;
using System.Text.Json.Nodes;
using CagriDenetci.Core;
using CagriDenetci.Core.Degerlendirme;
using CagriDenetci.Core.Rubrikler;
using CagriDenetci.Infrastructure.Sozlesme;

namespace CagriDenetci.Tests.Sozlesme;

/// <summary>1. katman: JSON Schema. Geçerli örnek geçmeli, bozuk her örnek doğru yerden yakalanmalı.</summary>
public sealed class SemaTestleri
{
    private static readonly DegerlendirmeSemasi Sema = DegerlendirmeSemasi.Yukle(RubrikV1.Surum);

    [Fact]
    public void Gecerli_ornek_semaya_uyar()
    {
        Assert.Empty(Sema.Dogrula(Ornek.DegerlendirmeJson));
    }

    [Fact]
    public void Eksik_kriter_yakalanir()
    {
        var hatalar = Sema.Dogrula(Boz(j => j["kriterler"]!.AsObject().Remove("kvkk_aydinlatma")));

        Assert.Contains(hatalar, h => h.Contains("kvkk_aydinlatma", StringComparison.Ordinal));
    }

    [Fact]
    public void Bilinmeyen_alan_yakalanir()
    {
        // LLM'in "puan" uydurması: şemada yok, additionalProperties:false sayesinde reddedilir.
        var hatalar = Sema.Dogrula(Boz(j => j["kriterler"]!["karsilama"]!["puan"] = 5));

        Assert.Contains(hatalar, h => h.StartsWith("/kriterler/karsilama", StringComparison.Ordinal));
    }

    [Fact]
    public void Gecersiz_durum_degeri_yakalanir()
    {
        var hatalar = Sema.Dogrula(Boz(j => j["kriterler"]!["karsilama"]!["durum"] = "kismen"));

        Assert.Contains(hatalar, h => h.StartsWith("/kriterler/karsilama/durum", StringComparison.Ordinal));
    }

    [Fact]
    public void Yanlis_tip_yakalanir()
    {
        var hatalar = Sema.Dogrula(Boz(j => j["kriterler"]!["karsilama"]!["kanitlar"]![0]!["segmentId"] = "bir"));

        Assert.Contains(hatalar, h => h.Contains("segmentId", StringComparison.Ordinal));
    }

    [Fact]
    public void Gecersiz_json_hata_olarak_doner_istisna_firlatmaz()
    {
        // LLM bazen JSON'u yarıda keser (max_tokens). Bu bir istisna değil, düzeltilecek bir hata.
        var hatalar = Sema.Dogrula("""{ "rubrikSurumu": "banka-cagri-v1", "kriterler": { """);

        Assert.Single(hatalar);
    }

    // --- Şema, C# tipleri ve rubrik aynı şeyi söylüyor mu? (sözleşme kaymasına karşı) ---

    [Fact]
    public void Sema_kriter_listesi_rubrikle_ayni()
    {
        var sema = JsonNode.Parse(Sema.Metin)!;
        var gerekli = sema["properties"]!["kriterler"]!["required"]!.AsArray().Select(n => n!.GetValue<string>());

        Assert.Equal(RubrikV1.Rubrik.Kriterler.Select(k => k.Id).Order(), gerekli.Order());
        Assert.Equal(RubrikV1.Surum, sema["properties"]!["rubrikSurumu"]!["enum"]![0]!.GetValue<string>());
    }

    [Fact]
    public void Sema_durum_degerleri_enum_ile_ayni()
    {
        var sema = JsonNode.Parse(Sema.Metin)!;
        var semadaki = sema["$defs"]!["kriterSonucu"]!["properties"]!["durum"]!["enum"]!.AsArray().Select(n => n!.GetValue<string>());
        var koddaki = Enum.GetValues<KriterDurumu>().Select(d => JsonSerializer.Serialize(d, SozlesmeJson.Ayarlar).Trim('"'));

        Assert.Equal(koddaki.Order(), semadaki.Order());
    }

    [Fact]
    public void Csharp_tipine_okunup_yeniden_yazilan_json_hala_semaya_uyar()
    {
        var tip = JsonSerializer.Deserialize<DegerlendirmeSonucu>(Ornek.DegerlendirmeJson, SozlesmeJson.Ayarlar)!;
        var yeniden = JsonSerializer.Serialize(tip, SozlesmeJson.Ayarlar);

        Assert.Empty(Sema.Dogrula(yeniden));
    }

    private static string Boz(Action<JsonNode> degistir)
    {
        var json = JsonNode.Parse(Ornek.DegerlendirmeJson)!;
        degistir(json);
        return json.ToJsonString();
    }
}
