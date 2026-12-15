using CagriDenetci.Core.Rubrikler;

namespace CagriDenetci.Core.Degerlendirme;

public enum CagriKarari
{
    Basarili,
    Gelistirilmeli,
    Basarisiz,
}

public sealed record CagriPuani(
    decimal Puan,
    CagriKarari Karar,
    IReadOnlyList<string> KritikIhlaller,
    IReadOnlyList<string> Ihlaller);

/// <summary>
/// LLM'in kararlarından puanı DETERMİNİSTİK olarak hesaplar. Aritmetiği LLM'e bırakmayız:
/// aynı kararlar her zaman aynı puanı vermeli, formül değişirse de LLM'i yeniden çağırmadan
/// eski sonuçlar yeniden puanlanabilmeli.
///
/// Puan = (uygun kriterlerin ağırlığı / uygulanabilir kriterlerin ağırlığı) × 100.
/// "Uygulanamaz" kriterler hem paydan hem paydadan çıkar: satış yapılmayan çağrı satış kriterinden puan kaybetmez.
/// Kritik bir ihlal varsa puan ne olursa olsun karar "Basarisiz".
/// </summary>
public static class Puanlayici
{
    public static CagriPuani Hesapla(DegerlendirmeSonucu sonuc, Rubrik rubrik)
    {
        ArgumentNullException.ThrowIfNull(sonuc);
        ArgumentNullException.ThrowIfNull(rubrik);

        int uygun = 0, uygulanabilir = 0;
        var kritikIhlaller = new List<string>();
        var ihlaller = new List<string>();

        foreach (var kriter in rubrik.Kriterler)
        {
            var durum = sonuc.Kriterler.TryGetValue(kriter.Id, out var ks)
                ? ks.Durum
                : throw new ArgumentException(
                    $"'{kriter.Id}' kriteri sonuçta yok. Puanlamadan önce SonucDogrulayici çalıştırılmalı.", nameof(sonuc));

            if (durum == KriterDurumu.Uygulanamaz)
            {
                continue;
            }

            uygulanabilir += kriter.Agirlik;

            if (durum == KriterDurumu.Uygun)
            {
                uygun += kriter.Agirlik;
            }
            else
            {
                ihlaller.Add(kriter.Id);
                if (kriter.Kritik)
                {
                    kritikIhlaller.Add(kriter.Id);
                }
            }
        }

        var puan = uygulanabilir == 0 ? 0m : Math.Round(100m * uygun / uygulanabilir, 1, MidpointRounding.AwayFromZero);

        var karar = kritikIhlaller.Count > 0 ? CagriKarari.Basarisiz
            : puan >= rubrik.BasariEsigi ? CagriKarari.Basarili
            : CagriKarari.Gelistirilmeli;

        return new CagriPuani(puan, karar, kritikIhlaller, ihlaller);
    }
}
