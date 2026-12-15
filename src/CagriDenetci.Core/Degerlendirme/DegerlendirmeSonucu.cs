namespace CagriDenetci.Core.Degerlendirme;

/// <summary>
/// LLM'in her kriter için vereceği karar. Puan değil, karar: puanı kod hesaplar (bkz. <see cref="Puanlayici"/>).
/// </summary>
public enum KriterDurumu
{
    Uygun,
    Ihlal,
    Uygulanamaz,
}

/// <summary>Transkriptten birebir alıntı. SegmentId ve alıntı Adım 8'de kodla doğrulanacak.</summary>
public sealed record Kanit(int SegmentId, string Alinti);

/// <summary>
/// Tek kriterin sonucu. Alan sırası bilinçli: <see cref="Gerekce"/> önce, <see cref="Durum"/> en sonda.
/// LLM JSON'u soldan sağa ürettiği için önce gerekçeyi yazıp sonra karar verir.
/// Karar önce gelseydi gerekçe, verilmiş bir kararı sonradan haklı çıkarmaya dönüşürdü.
/// </summary>
public sealed record KriterSonucu(string Gerekce, IReadOnlyList<Kanit> Kanitlar, KriterDurumu Durum);

/// <summary>
/// Değerlendiricinin (LLM) çıktısı: sözleşmenin kendisi.
/// Kriterler dizi değil, sözlük (kriter id → sonuç). JSON Schema'da her kriter "required" alan
/// olduğu için LLM bir kriteri atlayamaz ya da iki kez yazamaz.
/// </summary>
public sealed record DegerlendirmeSonucu(
    string RubrikSurumu,
    IReadOnlyDictionary<string, KriterSonucu> Kriterler,
    string Ozet);
