using System.Text.Json;
using CagriDenetci.Core;
using CagriDenetci.Core.Degerlendirme;
using CagriDenetci.Core.Rubrikler;
using CagriDenetci.Core.Transkriptler;

namespace CagriDenetci.Tests;

/// <summary>Testlerde kullanılan örnek dosyalar ve küçük sonuç kurucuları.</summary>
internal static class Ornek
{
    public static string Oku(string ad) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Ornekler", ad));

    public static string DegerlendirmeJson => Oku("degerlendirme-kart-kaybi.json");

    public static DegerlendirmeSonucu Degerlendirme =>
        JsonSerializer.Deserialize<DegerlendirmeSonucu>(DegerlendirmeJson, SozlesmeJson.Ayarlar)!;

    public static Transkript Transkript =>
        JsonSerializer.Deserialize<Transkript>(Oku("transkript-kart-kaybi.json"), SozlesmeJson.Ayarlar)!;

    /// <summary>Tüm kriterleri "uygun" kurar, verilenleri değiştirir. İhlallere otomatik bir kanıt eklenir.</summary>
    public static DegerlendirmeSonucu Sonuc(params (string Id, KriterDurumu Durum)[] degisiklikler)
    {
        var kriterler = RubrikV1.Rubrik.Kriterler.ToDictionary(
            k => k.Id,
            k => new KriterSonucu("Uygun bulundu.", [], KriterDurumu.Uygun));

        foreach (var (id, durum) in degisiklikler)
        {
            IReadOnlyList<Kanit> kanit = durum == KriterDurumu.Ihlal ? [new Kanit(1, "iyi günler")] : [];
            kriterler[id] = new KriterSonucu("Test gerekçesi.", kanit, durum);
        }

        return new DegerlendirmeSonucu(RubrikV1.Surum, kriterler, "Test özeti.");
    }
}
