namespace CagriDenetci.Core.Transkriptler;

public enum Konusmaci
{
    Temsilci,
    Musteri,
}

/// <summary>
/// Konuşmanın bir parçası: bir konuşmacının kesintisiz söylediği cümle(ler).
/// Id, değerlendirmedeki kanıtların bağlandığı çapadır: "segment 4'te şunu dedi".
/// </summary>
public sealed record Segment(int Id, Konusmaci Konusmaci, double BaslangicSn, double BitisSn, string Metin);

/// <summary>
/// Değerlendiricinin girdisi. STT (Adım 6) ses dosyasından bunu üretecek,
/// sentetik üretici (Adım 4) ise doğrudan bunu yazacak.
/// </summary>
public sealed record Transkript(string CagriId, IReadOnlyList<Segment> Segmentler)
{
    public Segment? Bul(int segmentId) => Segmentler.FirstOrDefault(s => s.Id == segmentId);
}
