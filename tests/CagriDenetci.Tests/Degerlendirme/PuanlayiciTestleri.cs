using CagriDenetci.Core.Degerlendirme;
using CagriDenetci.Core.Rubrikler;
using static CagriDenetci.Core.Degerlendirme.KriterDurumu;

namespace CagriDenetci.Tests.Degerlendirme;

public sealed class PuanlayiciTestleri
{
    private static readonly Rubrik R = RubrikV1.Rubrik;

    [Fact]
    public void Ornek_cagri_kritik_ihlal_yuzunden_basarisiz()
    {
        // Uygulanabilir: 100 - yanıltıcı satış (10) - şikâyet (5) = 85
        // Uygun: 85 - hassas veri (20) = 65  →  65 / 85 = %76,5
        var p = Puanlayici.Hesapla(Ornek.Degerlendirme, R);

        Assert.Equal(76.5m, p.Puan);
        Assert.Equal(CagriKarari.Basarisiz, p.Karar);
        Assert.Equal(["hassas_veri_talebi"], p.KritikIhlaller);
    }

    [Fact]
    public void Hepsi_uygunsa_100_ve_basarili()
    {
        var p = Puanlayici.Hesapla(Ornek.Sonuc(), R);

        Assert.Equal(100m, p.Puan);
        Assert.Equal(CagriKarari.Basarili, p.Karar);
    }

    [Fact]
    public void Uygulanamaz_kriterler_puan_kaybettirmez()
    {
        var p = Puanlayici.Hesapla(Ornek.Sonuc(("yaniltici_satis", Uygulanamaz), ("sikayet_yonetimi", Uygulanamaz)), R);

        Assert.Equal(100m, p.Puan);
    }

    [Fact]
    public void Kritik_ihlal_yuksek_puani_ezer()
    {
        // Yalnızca KVKK ihlali: puan 85, ama karar yine Basarisiz.
        var p = Puanlayici.Hesapla(Ornek.Sonuc(("kvkk_aydinlatma", Ihlal)), R);

        Assert.Equal(85m, p.Puan);
        Assert.Equal(CagriKarari.Basarisiz, p.Karar);
    }

    [Theory]
    // doğru bilgi (15) + karşılama (5) ihlal → 80: eşikte, başarılı sayılır
    [InlineData(new[] { "dogru_bilgi", "karsilama" }, 80, CagriKarari.Basarili)]
    // + kapanış (5) → 75: eşiğin altı
    [InlineData(new[] { "dogru_bilgi", "karsilama", "kapanis" }, 75, CagriKarari.Gelistirilmeli)]
    public void Basari_esigi_sinirinda_dogru_karar(string[] ihlaller, int beklenenPuan, CagriKarari beklenenKarar)
    {
        var p = Puanlayici.Hesapla(Ornek.Sonuc([.. ihlaller.Select(id => (id, Ihlal))]), R);

        Assert.Equal(beklenenPuan, p.Puan);
        Assert.Equal(beklenenKarar, p.Karar);
        Assert.Empty(p.KritikIhlaller);
    }

    [Fact]
    public void Eksik_kriterle_puanlama_reddedilir()
    {
        var s = Ornek.Sonuc();
        var eksik = s with { Kriterler = s.Kriterler.Where(p => p.Key != "kapanis").ToDictionary() };

        Assert.Throws<ArgumentException>(() => Puanlayici.Hesapla(eksik, R));
    }
}
