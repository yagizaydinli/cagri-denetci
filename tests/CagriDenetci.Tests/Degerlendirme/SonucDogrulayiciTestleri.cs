using CagriDenetci.Core.Degerlendirme;
using CagriDenetci.Core.Rubrikler;

namespace CagriDenetci.Tests.Degerlendirme;

/// <summary>2. katman: anlamsal kurallar. Hepsi şemadan geçen ama yine de yanlış olan sonuçlar.</summary>
public sealed class SonucDogrulayiciTestleri
{
    private static readonly Rubrik R = RubrikV1.Rubrik;

    [Fact]
    public void Gecerli_ornek_transkriptle_birlikte_hatasiz()
    {
        Assert.Empty(SonucDogrulayici.Dogrula(Ornek.Degerlendirme, R, Ornek.Transkript));
    }

    [Fact]
    public void Kanitsiz_ihlal_reddedilir()
    {
        var sonuc = DegistirKriter(Ornek.Degerlendirme, "uslup_empati",
            ks => ks with { Durum = KriterDurumu.Ihlal, Kanitlar = [] });

        var hata = Assert.Single(SonucDogrulayici.Dogrula(sonuc, R));
        Assert.Equal("kriterler.uslup_empati.kanitlar", hata.Alan);
    }

    [Fact]
    public void Her_zaman_uygulanan_kritere_uygulanamaz_denemez()
    {
        // LLM'in kaçış yolu: emin olmadığı kriteri "uygulanamaz" diyerek puandan düşürmek.
        var sonuc = Ornek.Sonuc(("hassas_veri_talebi", KriterDurumu.Uygulanamaz));

        var hata = Assert.Single(SonucDogrulayici.Dogrula(sonuc, R));
        Assert.Equal("kriterler.hassas_veri_talebi.durum", hata.Alan);
    }

    [Fact]
    public void Uydurma_alinti_yakalanir()
    {
        var sonuc = DegistirKriter(Ornek.Degerlendirme, "hassas_veri_talebi",
            ks => ks with { Kanitlar = [new Kanit(5, "CVV kodunuzu söyler misiniz")] });

        var hata = Assert.Single(SonucDogrulayici.Dogrula(sonuc, R, Ornek.Transkript));
        Assert.Equal("kriterler.hassas_veri_talebi.kanitlar[0].alinti", hata.Alan);
    }

    [Fact]
    public void Olmayan_segment_yakalanir()
    {
        var sonuc = DegistirKriter(Ornek.Degerlendirme, "karsilama",
            ks => ks with { Kanitlar = [new Kanit(99, "iyi günler")] });

        var hata = Assert.Single(SonucDogrulayici.Dogrula(sonuc, R, Ornek.Transkript));
        Assert.Equal("kriterler.karsilama.kanitlar[0].segmentId", hata.Alan);
    }

    [Fact]
    public void Buyuk_harf_ve_noktalama_farki_alintiyi_gecersiz_kilmaz()
    {
        // Segment 1: "İyi günler, Mavi Bank'a hoş geldiniz, ben Elif."
        var sonuc = DegistirKriter(Ornek.Degerlendirme, "karsilama",
            ks => ks with { Kanitlar = [new Kanit(1, "İYİ GÜNLER Mavi Bank'a hoş geldiniz")] });

        Assert.Empty(SonucDogrulayici.Dogrula(sonuc, R, Ornek.Transkript));
    }

    [Theory]
    [InlineData("İYİ GÜNLER", "iyi günler")]
    [InlineData("KIRMIZI ışık", "kırmızı ışık")]
    [InlineData("  şifrenizi,   söyler   misiniz? ", "şifrenizi söyler misiniz")]
    public void Normalize_turkce_harf_kurallarina_uyar(string girdi, string beklenen)
    {
        Assert.Equal(beklenen, SonucDogrulayici.Normalize(girdi));
    }

    [Fact]
    public void Yanlis_rubrik_surumu_ve_bos_ozet_yakalanir()
    {
        var sonuc = Ornek.Degerlendirme with { RubrikSurumu = "banka-cagri-v0", Ozet = " " };

        var alanlar = SonucDogrulayici.Dogrula(sonuc, R).Select(h => h.Alan);
        Assert.Equal(["rubrikSurumu", "ozet"], alanlar);
    }

    private static DegerlendirmeSonucu DegistirKriter(DegerlendirmeSonucu s, string id, Func<KriterSonucu, KriterSonucu> f)
    {
        var yeni = s.Kriterler.ToDictionary(p => p.Key, p => p.Value);
        yeni[id] = f(yeni[id]);
        return s with { Kriterler = yeni };
    }
}
