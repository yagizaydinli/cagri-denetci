using System.Text.RegularExpressions;
using CagriDenetci.Core.Rubrikler;

namespace CagriDenetci.Tests.Degerlendirme;

public sealed partial class RubrikTestleri
{
    private static readonly Rubrik R = RubrikV1.Rubrik;

    [Fact]
    public void Agirliklar_toplami_100()
    {
        Assert.Equal(100, R.Kriterler.Sum(k => k.Agirlik));
    }

    [Fact]
    public void Idler_benzersiz_ve_snake_case()
    {
        Assert.Equal(R.Kriterler.Count, R.Kriterler.Select(k => k.Id).Distinct().Count());
        Assert.All(R.Kriterler, k => Assert.Matches(SnakeCase(), k.Id));
    }

    [Fact]
    public void Uygulanamaz_olabilen_her_kriterin_kosulu_yazili()
    {
        // Koşul yazılmazsa LLM "uygulanamaz"ı keyfine göre seçer. Bu kaçış yolunu kapatıyoruz.
        Assert.All(R.Kriterler, k => Assert.Equal(k.UygulanamazOlabilir, !string.IsNullOrWhiteSpace(k.UygulanamazKosulu)));
    }

    [Fact]
    public void Her_kriterin_uygun_ve_ihlal_tanimi_var()
    {
        Assert.All(R.Kriterler, k =>
        {
            Assert.False(string.IsNullOrWhiteSpace(k.UygunTanimi));
            Assert.False(string.IsNullOrWhiteSpace(k.IhlalTanimi));
        });
    }

    [GeneratedRegex("^[a-z]+(_[a-z]+)*$")]
    private static partial Regex SnakeCase();
}
