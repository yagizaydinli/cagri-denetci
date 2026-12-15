using System.Globalization;
using System.Text;
using CagriDenetci.Core.Rubrikler;
using CagriDenetci.Core.Transkriptler;

namespace CagriDenetci.Core.Degerlendirme;

public sealed record DogrulamaHatasi(string Alan, string Mesaj)
{
    public override string ToString() => $"{Alan}: {Mesaj}";
}

/// <summary>
/// Doğrulamanın 2. katmanı (anlamsal). Şema "biçim doğru mu?" diye sorar, bu sınıf "anlamlı mı?" diye.
/// Bu kurallar strict JSON Schema ile ifade edilemiyor ya da rubriğe/transkripte bakmayı gerektiriyor.
/// Buradan dönen hatalar Adım 8'de LLM'e geri verilip düzeltmesi istenecek (repair retry).
/// Mesajlar bu yüzden hem insanın hem modelin anlayacağı netlikte yazıldı.
/// </summary>
public static class SonucDogrulayici
{
    public const int GerekceMaks = 600;
    public const int OzetMaks = 800;
    public const int AlintiMaks = 300;

    public static IReadOnlyList<DogrulamaHatasi> Dogrula(DegerlendirmeSonucu sonuc, Rubrik rubrik, Transkript? transkript = null)
    {
        ArgumentNullException.ThrowIfNull(sonuc);
        ArgumentNullException.ThrowIfNull(rubrik);

        var hatalar = new List<DogrulamaHatasi>();

        if (sonuc.RubrikSurumu != rubrik.Surum)
        {
            hatalar.Add(new("rubrikSurumu", $"'{sonuc.RubrikSurumu}' yerine '{rubrik.Surum}' olmalı."));
        }

        UzunlukKontrol(hatalar, "ozet", sonuc.Ozet, OzetMaks);

        foreach (var kriter in rubrik.Kriterler)
        {
            if (!sonuc.Kriterler.TryGetValue(kriter.Id, out var ks))
            {
                hatalar.Add(new($"kriterler.{kriter.Id}", "Kriter eksik; rubrikteki her kriter değerlendirilmeli."));
                continue;
            }

            KriterKontrol(hatalar, kriter, ks, transkript);
        }

        foreach (var fazla in sonuc.Kriterler.Keys.Where(id => rubrik.Bul(id) is null))
        {
            hatalar.Add(new($"kriterler.{fazla}", "Rubrikte böyle bir kriter yok."));
        }

        return hatalar;
    }

    private static void KriterKontrol(List<DogrulamaHatasi> hatalar, Kriter kriter, KriterSonucu ks, Transkript? transkript)
    {
        var alan = $"kriterler.{kriter.Id}";

        UzunlukKontrol(hatalar, $"{alan}.gerekce", ks.Gerekce, GerekceMaks);

        if (ks.Durum == KriterDurumu.Ihlal && ks.Kanitlar.Count == 0)
        {
            hatalar.Add(new($"{alan}.kanitlar", "'ihlal' kararı en az bir kanıt alıntısı gerektirir."));
        }

        if (ks.Durum == KriterDurumu.Uygulanamaz && !kriter.UygulanamazOlabilir)
        {
            hatalar.Add(new($"{alan}.durum", "Bu kriter her çağrıda uygulanır; 'uygulanamaz' seçilemez."));
        }

        for (var i = 0; i < ks.Kanitlar.Count; i++)
        {
            KanitKontrol(hatalar, $"{alan}.kanitlar[{i}]", ks.Kanitlar[i], transkript);
        }
    }

    private static void KanitKontrol(List<DogrulamaHatasi> hatalar, string alan, Kanit kanit, Transkript? transkript)
    {
        UzunlukKontrol(hatalar, $"{alan}.alinti", kanit.Alinti, AlintiMaks);

        if (transkript is null)
        {
            return;
        }

        var segment = transkript.Bul(kanit.SegmentId);
        if (segment is null)
        {
            hatalar.Add(new($"{alan}.segmentId", $"Transkriptte {kanit.SegmentId} numaralı segment yok."));
            return;
        }

        // Halüsinasyon kontrolü: model alıntıyı uydurmuş ya da başka segmentten almış olabilir.
        if (!Normalize(segment.Metin).Contains(Normalize(kanit.Alinti), StringComparison.Ordinal))
        {
            hatalar.Add(new($"{alan}.alinti", $"Alıntı {kanit.SegmentId} numaralı segmentte birebir geçmiyor."));
        }
    }

    private static void UzunlukKontrol(List<DogrulamaHatasi> hatalar, string alan, string deger, int maks)
    {
        if (string.IsNullOrWhiteSpace(deger))
        {
            hatalar.Add(new(alan, "Boş olamaz."));
        }
        else if (deger.Length > maks)
        {
            hatalar.Add(new(alan, $"En fazla {maks} karakter olmalı ({deger.Length} karakter)."));
        }
    }

    /// <summary>
    /// Küçük harf (Türkçe kurallarıyla: I→ı, İ→i), noktalama yok, tek boşluk.
    /// Model alıntıda büyük/küçük harfi ya da virgülü değiştirse bile eşleşme bozulmasın.
    /// </summary>
    internal static string Normalize(string metin)
    {
        var tr = CultureInfo.GetCultureInfo("tr-TR");
        var sb = new StringBuilder(metin.Length);
        var oncekiBosluk = true;
        foreach (var c in metin.ToLower(tr))
        {
            if (char.IsLetterOrDigit(c))
            {
                sb.Append(c);
                oncekiBosluk = false;
            }
            else if (!oncekiBosluk)
            {
                sb.Append(' ');
                oncekiBosluk = true;
            }
        }
        return sb.ToString().TrimEnd();
    }
}
