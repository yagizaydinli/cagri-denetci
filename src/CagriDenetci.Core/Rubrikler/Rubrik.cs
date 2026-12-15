namespace CagriDenetci.Core.Rubrikler;

/// <summary>
/// Sürümlü kriter listesi. Her değerlendirme sonucu hangi rubrik sürümüyle üretildiğini taşır.
/// Kriter eklenir ya da tanımı değişirse sürüm artar. Eski ve yeni sonuçlar böylece karıştırılmaz,
/// eval raporları da ancak aynı sürüm içinde karşılaştırılır.
/// </summary>
public sealed record Rubrik(string Surum, IReadOnlyList<Kriter> Kriterler, decimal BasariEsigi)
{
    public Kriter? Bul(string id) => Kriterler.FirstOrDefault(k => k.Id == id);
}
