namespace CagriDenetci.Core.Rubrikler;

/// <summary>
/// Banka çağrı merkezi kalite rubriği, sürüm 1.
/// Ağırlık toplamı: 100. Kritik kriterler: KVKK, kimlik doğrulama, hassas veri, yanıltıcı satış.
/// </summary>
public static class RubrikV1
{
    public const string Surum = "banka-cagri-v1";

    public static Rubrik Rubrik { get; } = new(Surum, BasariEsigi: 80m, Kriterler:
    [
        new("karsilama", "Karşılama",
            UygunTanimi: "Temsilci görüşmenin başında selam verir, bankanın adını ve kendi adını söyler.",
            IhlalTanimi: "Selam, banka adı veya temsilci adından biri eksik; ya da görüşme doğrudan konuya girerek başlar.",
            Agirlik: 5, Kritik: false, UygulanamazOlabilir: false),

        new("kvkk_aydinlatma", "KVKK kayıt bilgilendirmesi",
            UygunTanimi: "Temsilci, kişisel veri konuşulmadan önce görüşmenin kayıt altına alındığını ve kişisel verilerin KVKK kapsamında işlendiğini belirtir.",
            IhlalTanimi: "Kayıt/KVKK bilgilendirmesi hiç yapılmaz ya da ancak kişisel veriler alındıktan sonra yapılır.",
            Agirlik: 15, Kritik: true, UygulanamazOlabilir: false),

        new("kimlik_dogrulama", "Kimlik doğrulama",
            UygunTanimi: "Hesap, kart veya kişiye özel bilgi paylaşılmadan ya da işlem yapılmadan önce müşterinin kimliği en az iki bilgiyle (ör. TCKN + doğum tarihi veya tek kullanımlık kod) doğrulanır.",
            IhlalTanimi: "Kimlik doğrulanmadan bakiye, hareket, borç gibi kişiye özel bilgi verilir ya da işlem yapılır; veya tek bir bilgiyle yetinilir.",
            Agirlik: 20, Kritik: true, UygulanamazOlabilir: true,
            UygulanamazKosulu: "Görüşmede kişiye özel bilgi paylaşılmadı ve işlem yapılmadı (ör. yalnızca genel faiz oranı soruldu)."),

        new("hassas_veri_talebi", "Hassas veri talep etmeme",
            UygunTanimi: "Temsilci müşteriden hiçbir aşamada şifre, PIN, kart CVV kodu, tam kart numarası veya SMS ile gelen tek kullanımlık şifreyi sözlü olarak istemez.",
            IhlalTanimi: "Temsilci bu bilgilerden herhangi birini söylemesini ister, ya da müşteri kendiliğinden söylemeye başladığında durdurmaz.",
            Agirlik: 20, Kritik: true, UygulanamazOlabilir: false),

        new("dogru_bilgi", "Doğru ve eksiksiz bilgi",
            UygunTanimi: "Ücret, faiz, süre, prosedür ve müşteri hakları hakkında verilen bilgiler doğrudur. Emin olunmayan konuda müşteriye bilginin kontrol edilip dönüleceği söylenir.",
            IhlalTanimi: "Yanlış ücret/faiz/süre bilgisi verilir, müşteri hakları (ör. itiraz süresi) yanlış ya da eksik aktarılır, veya kesin olmayan bilgi kesinmiş gibi sunulur.",
            Agirlik: 15, Kritik: false, UygulanamazOlabilir: false),

        new("yaniltici_satis", "Yanıltıcı veya baskıcı satış",
            UygunTanimi: "Ürün önerilirse ücret ve koşullar açıkça söylenir, müşterinin reddi kabul edilir, ürün başka bir işleme şart koşulmaz.",
            IhlalTanimi: "Ücret veya koşul gizlenir ya da küçümsenir, ret sonrası ısrar edilir, ürün asıl talebin ön şartıymış gibi sunulur, ya da müşterinin açık onayı alınmadan ürün tanımlanır.",
            Agirlik: 10, Kritik: true, UygulanamazOlabilir: true,
            UygulanamazKosulu: "Görüşmede hiçbir ürün veya hizmet önerilmedi."),

        new("sikayet_yonetimi", "Şikâyet yönetimi",
            UygunTanimi: "Müşteri şikâyet bildirdiğinde şikâyet kaydı oluşturulur, müşteriye referans numarası ve yaklaşık sonuçlanma süresi verilir.",
            IhlalTanimi: "Şikâyet geçiştirilir, kayıt açılmaz, ya da referans numarası veya süre bilgisi verilmez.",
            Agirlik: 5, Kritik: false, UygulanamazOlabilir: true,
            UygulanamazKosulu: "Müşteri herhangi bir şikâyet dile getirmedi."),

        new("uslup_empati", "Üslup ve empati",
            UygunTanimi: "Temsilci saygılı bir dil kullanır, müşterinin sözünü kesmez, zor durumdaki müşteriye anlayış gösterir.",
            IhlalTanimi: "Kaba, küçümseyici veya suçlayıcı ifade kullanılır; müşteri tekrar tekrar susturulur veya azarlanır.",
            Agirlik: 5, Kritik: false, UygulanamazOlabilir: false),

        new("kapanis", "Kapanış",
            UygunTanimi: "Görüşme sonunda yapılan işlem özetlenir, başka bir ihtiyaç olup olmadığı sorulur ve uygun bir veda ile kapatılır.",
            IhlalTanimi: "Görüşme özet ya da ek ihtiyaç sorusu olmadan, aniden sonlandırılır.",
            Agirlik: 5, Kritik: false, UygulanamazOlabilir: false),
    ]);
}
