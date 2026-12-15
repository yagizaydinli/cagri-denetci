namespace CagriDenetci.Core.Rubrikler;

/// <summary>
/// Bir kalite kriteri. Tanımlar "operasyonel" yazılır: belirsiz "temsilci nazik miydi?" yerine
/// neyin uygun, neyin ihlal sayılacağı açıkça söylenir. Aynı metin üç yerde kullanılacak:
///  - Değerlendirici LLM'in istemi (Adım 8)
///  - Sentetik ihlal üreticisi (Adım 4)
///  - İnsan okuyucu (pano, rapor)
/// </summary>
/// <param name="Id">JSON'da kullanılan sabit anahtar (snake_case). Değişirse rubrik sürümü de değişir.</param>
/// <param name="Agirlik">Toplam puandaki payı. Rubrikteki tüm ağırlıkların toplamı 100.</param>
/// <param name="Kritik">İhlal edilirse puan ne olursa olsun çağrı başarısız sayılır (çağrı merkezlerindeki "fatal error").</param>
/// <param name="UygulanamazOlabilir">Bazı kriterler her çağrıda geçerli değil (ör. satış yoksa yanıltıcı satış).</param>
public sealed record Kriter(
    string Id,
    string Ad,
    string UygunTanimi,
    string IhlalTanimi,
    int Agirlik,
    bool Kritik,
    bool UygulanamazOlabilir,
    string? UygulanamazKosulu = null);
