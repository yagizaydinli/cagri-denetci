using System.Text.Json;
using System.Text.Json.Serialization;

namespace CagriDenetci.Core;

/// <summary>
/// Sözleşme JSON'unun tek serileştirme ayarı: camelCase alanlar, küçük harfli enum değerleri
/// ("ihlal", "temsilci"). Şema dosyası, LLM çıktısı ve veritabanı aynı biçimi kullanır.
/// </summary>
public static class SozlesmeJson
{
    public static JsonSerializerOptions Ayarlar { get; } = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        WriteIndented = true,
    };
}
