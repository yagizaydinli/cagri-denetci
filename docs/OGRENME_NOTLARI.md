# Öğrenme Notları — Çağrı Denetçi

Her adımda ne yaptık, neden yaptık ve neyi öğrendik.

---

## Adım 1 — İskelet ve altyapı (2026-12-10)

### Kısaca
Henüz hiç AI kodu yok. Yaptığımız şey AI kodunun üzerine oturacağı **zemin**:
proje yapısı, veritabanı, kuyruk, izleme paneli ve "sistem sağlıklı mı?" sorusunun cevabı.

### Proje yapısı ve nedeni

```
src/
  CagriDenetci.Core            → alan modeli + arayüzler. Hiçbir pakete bağımlı değil.
  CagriDenetci.Infrastructure  → Postgres, Redis, telemetri (ileride LLM ve STT istemcileri)
  CagriDenetci.Api             → HTTP kapısı: dosya kabul eder, sonuç gösterir
  CagriDenetci.Worker          → ağır işi yapan arka plan süreci (STT, LLM)
evals/CagriDenetci.Evals       → kalite ölçüm koşucusu (Adım 9)
tests/CagriDenetci.Tests       → birim ve entegrasyon testleri
```

- **Core neden bağımlılıksız?** LLM sağlayıcısı çok hızlı değişiyor: bugün Groq, yarın Gemini ya da yerel model.
  Değerlendirme mantığı (rubrik, puanlama kuralları) bu değişimden etkilenmemeli.
  Sağlayıcıya özgü her şey Infrastructure'da duruyor.
- **Api ve Worker neden ayrı?** Bir çağrının sese dökülüp değerlendirilmesi 10–60 saniye sürebilir.
  HTTP isteğini bu kadar açık tutmak hem kullanıcıyı bekletir hem de sunucunun bağlantı kapasitesini tüketir.
  Bu yüzden Api işi kabul edip hemen döner, Worker işi arkada yapar. Bu yapıyı Adım 11'de tamamlayacağız.
- **Evals neden ayrı bir proje?** Kalite ölçümü test değildir: ücretli/kotalı API çağırır ve dakikalar sürer.
  Her `dotnet test` çalıştığında koşmamalı.

### Ortak derleme ayarları
- `Directory.Build.props`: Tüm projeler için .NET 10, nullable ve **uyarıları hata say** (TreatWarningsAsErrors).
  LLM'den gelen veri sık sık beklenmedik biçimde eksik ya da `null` olur. Derleyicinin null kontrolünü baştan zorunlu kılıyoruz.
- `Directory.Packages.props` (Central Package Management): Paket sürümleri tek dosyada.
  NuGet ilk denemede .NET 11 paketlerini getirdi, biz .NET 10 LTS çizgisine sabitledik.
  Sürümleri tek yerde tutunca bu tür kaymalar gözden kaçmıyor.

### Altyapı (docker-compose)
| Servis | Port | Ne için |
|---|---|---|
| Postgres + pgvector | 5433 | Çağrılar, sonuçlar, LLM çağrı kayıtları; Adım 10'da vektör arama |
| Redis | 6380 | Adım 11'de iş kuyruğu (Redis Streams) |
| Aspire Dashboard | 18888 (arayüz), 4317 (veri girişi) | Trace, log ve metrikleri gösteren panel |

- Her servise **bellek tavanı** (`mem_limit`) konuldu, çünkü laptopta ~10 GB RAM var.
- Redis `noeviction` modunda. Bellek dolarsa eski veriyi sessizce silmez, hata verir.
  Kuyrukta bekleyen bir işin sessizce kaybolması, hata almaktan çok daha kötü.
- Postgres şifresi `.env` dosyasında duruyor ve `.env` git'e girmiyor. Örnek değerler `.env.example` dosyasında.

### Gözlemlenebilirlik (observability): AI sistemlerinde neden baştan kuruluyor?
Normal bir API'de hata genelde açıktır: 500 döner, log'a bakarsın.
AI sisteminde ise hata çoğu zaman **sessizdir**. Sistem 200 döner ama puan yanlıştır, ya da bir çağrı 3 sentlik token yakmıştır.
Bunu anlamanın tek yolu her adımın kaydını tutmak:
- **Trace (iz):** Bir isteğin yolculuğu. Her adım bir **span**. Worker'ın açılış kontrolünün altında SQL sorgusunun kendi span'ını gördük.
  İleride bir çağrı için şu zinciri göreceğiz: `STT (4.2 sn) → maskeleme (3 ms) → LLM (2.1 sn, 1840 token)`.
- **Metrik:** Sayılar ve dağılımlar (istek süresi, ileride token/maliyet).
- **Log:** Olaylar. Yapılandırılmış (structured) olduğu için `{Ad}` gibi alanlarla aranabiliyor.

`CagriDiagnostics` (Core) .NET'in kendi `ActivitySource`/`Meter` tiplerini kullanıyor.
OpenTelemetry yalnızca Infrastructure'da duruyor. Yani Core, izleme kütüphanesinden de bağımsız.

### Sağlık kontrolleri: live ve ready farkı
- `/health/live`: "Süreç ayakta mı?" Bağımlılıklara bakmaz.
- `/health/ready`: "İş kabul edebilir mi?" Postgres'e (pgvector eklentisi dahil) ve Redis'e bakar.

**Neden iki ayrı uç nokta?** Postgres 30 saniyeliğine gittiğinde uygulamayı yeniden başlatmak hiçbir şeyi çözmez.
Doğru tepki, o sürede uygulamaya trafik göndermemektir.
Kubernetes gibi platformlar da tam olarak bu ikisini ayrı sorar (liveness ve readiness probe).

Kontrolleri hazır paket yerine kendimiz yazdık:
1. Hazır paketler StackExchange.Redis 2.x'e göre derlenmiş, biz 3.x kullanıyoruz.
2. "Bağlantı açılıyor" bize yetmiyor, pgvector eklentisinin kurulu olduğunu da doğrulamak istiyoruz.
   Eklenti yoksa sonuç `Degraded` (yarı sağlıklı) oluyor.

### Hata yönetimi kararları
- **Fail fast:** Bağlantı cümlesi eksikse uygulama açılışta, ne yapılması gerektiğini söyleyen bir mesajla durur.
- **Retry + exponential backoff:** Worker açılışta bağımlılıklar hazır değilse 2, 4, 8, 16… saniye arayla yeniden dener.
  Aynı desen Adım 3'te LLM'in 429 (rate limit) hatalarında kullanılacak.
- **Problem details:** API hataları standart JSON olarak döner, yığın izi (stack trace) dışarı sızmaz.

### Testler
| Test | Ne kanıtlıyor |
|---|---|
| `Live_bagimliliklara_bakmadan_200_doner` | Redis yokken bile live 200 dönüyor |
| `Ready_redis_yoksa_503_ve_redis_unhealthy_doner` | Hata yolu: Redis yoksa 503 dönüyor ve suçlu olarak redis gösteriliyor |
| `Ready_altyapi_ayaktayken_200_ve_pgvector_doner` | Entegrasyon testi (docker gerekli) |

Sadece başarılı yolu değil, **hata yolunu da test ediyoruz**.

### Ölçülenler
- `/health/ready`: Postgres ilk bağlantıda 316 ms (havuz soğuk), Redis ping 1,8 ms.
- Worker açılış kontrolü: Postgres hazır (pgvector 1.0.0), Redis hazır.
- Aspire Dashboard'da `cagri-api` ve `cagri-worker` izleri görüldü.

### Kendini test et
1. Neden `/health/ready` başarısız olduğunda uygulamayı yeniden başlatmıyoruz?
2. Core projesi neden hiçbir NuGet paketine bağımlı değil? Hangi değişiklikten bizi koruyor?
3. Redis'te `noeviction` yerine `allkeys-lru` seçseydik kuyruk için ne risk olurdu?
4. AI sisteminde "sessiz hata" ne demek? Trace bunu nasıl yakalamamıza yardım eder?

---

## Adım 2 — Rubrik ve çıktı sözleşmesi (2026-12-10)

### Kısaca
LLM'den ne isteyeceğimizi ve cevabı nasıl kabul edeceğimizi **kod yazmadan önce** sabitledik.
Bu bir API sözleşmesi gibi: frontend ve backend'in OpenAPI üzerinde anlaşması neyse,
bizim kodumuzun LLM ile anlaşması da bu JSON Schema.

### Rubrik (`RubrikV1`): 9 kriter, ağırlık toplamı 100
| Kriter | Ağırlık | Kritik | Uygulanamaz olabilir mi? |
|---|---|---|---|
| karsilama | 5 | | |
| kvkk_aydinlatma | 15 | ✔ | |
| kimlik_dogrulama | 20 | ✔ | ✔ (kişiye özel bilgi paylaşılmadıysa) |
| hassas_veri_talebi | 20 | ✔ | |
| dogru_bilgi | 15 | | |
| yaniltici_satis | 10 | ✔ | ✔ (ürün önerilmediyse) |
| sikayet_yonetimi | 5 | | ✔ (şikâyet yoksa) |
| uslup_empati | 5 | | |
| kapanis | 5 | | |

- **Operasyonel tanım:** Her kriterde "uygun" ve "ihlal" açıkça yazıldı.
  "Temsilci nazik miydi?" gibi bir soruya iki insan bile farklı cevap verir, LLM'den tutarlılık beklenemez.
  Aynı tanımlar Adım 4'te sentetik ihlal üretirken de kullanılacak. Üretici ile denetçi aynı tanımı okuyor.
- **Kritik kriter:** Çağrı merkezlerindeki "fatal error" kavramı. Temsilci kart şifresini istediyse
  diğer her şeyi mükemmel yapmış olması önemli değil, çağrı başarısızdır.
- **"Uygulanamaz"ın koşulu yazılı:** Koşul yazılmazsa LLM emin olmadığı kriteri "uygulanamaz" diyerek geçiştirebilir.
  Bu kaçış yolunu hem tanımla hem kodla kapattık. Örneğin `hassas_veri_talebi` hiçbir zaman uygulanamaz olamaz.
- **Sürüm (`banka-cagri-v1`):** Her sonuç hangi rubrikle üretildiğini taşır. Rubrik değişince eval sonuçları karışmaz.

### Dört tasarım kararı (ve nedenleri)

**1. LLM karar verir, puanı kod hesaplar.**
LLM'e "100 üzerinden puan ver" demiyoruz. Her kriter için yalnızca `uygun / ihlal / uygulanamaz` kararı istiyoruz.
Puanı `Puanlayici` hesaplıyor: `uygun ağırlık / uygulanabilir ağırlık × 100`.
- Aritmetik deterministik olmalı. Aynı kararlar her zaman aynı puanı verir.
- Formül değişirse LLM'i yeniden çağırmadan (yani ücret ödemeden) eski çağrılar yeniden puanlanabilir.

**2. 1–5 skalası yerine ikili karar.**
LLM'ler "3 mü 4 mü?" sorusunda tutarsızdır. İkili kararı ise sentetik etiketlerle
**precision/recall** olarak ölçebiliriz (Adım 9). Ölçemediğimiz şeyi iyileştiremeyiz.

**3. Kanıt zorunlu ve doğrulanabilir.**
Her ihlal en az bir kanıt ister: `{segmentId, alinti}`. Alıntı serbest metin değil, transkriptte **birebir** geçmeli.
`SonucDogrulayici` bunu kodla kontrol ediyor. Böylece LLM'in uydurduğu kanıt (halüsinasyon) yakalanıyor.
Testte modelin olmayan bir "CVV kodunuzu söyler misiniz" alıntısı uydurduğu durumu yakaladık.

**4. JSON'da alan sırası: önce `gerekce`, sonra `durum`.**
LLM metni soldan sağa üretir. Karar önce gelirse gerekçe, verilmiş kararı sonradan haklı çıkarmaya dönüşür.
Gerekçe önce gelirse model önce düşünür, sonra karar verir.
Bu, structured output içindeki küçük bir "chain of thought".

**Ek: kriterler dizi değil, nesne (sözlük).**
`"kriterler": { "karsilama": {...}, "kvkk_aydinlatma": {...} }`. Şemada her kriter `required` olduğu için
LLM bir kriteri atlayamaz ya da iki kez yazamaz. Dizi kullansaydık bunu ancak kodda yakalayabilirdik.

### İki katmanlı doğrulama
| Katman | Nerede | Ne yakalar |
|---|---|---|
| 1. Sözdizimsel (JSON Schema) | `DegerlendirmeSemasi` (Infrastructure, JsonSchema.Net) | Eksik kriter, bilinmeyen alan (ör. LLM'in uydurduğu `"puan"`), yanlış tip, geçersiz enum, yarıda kesilmiş JSON |
| 2. Anlamsal | `SonucDogrulayici` (Core, saf C#) | Kanıtsız ihlal, izinsiz "uygulanamaz", olmayan segment, uydurma alıntı, uzunluk sınırları, yanlış rubrik sürümü |

**Neden şema her şeyi yapmıyor?** Adım 3'te bu şemayı LLM'e "strict structured output" olarak vereceğiz.
Strict mod yalnızca sınırlı sayıda anahtar kelimeyi destekliyor (type, enum, required, additionalProperties).
"İhlal ise en az bir kanıt" gibi alanlar arası kuralları ve transkripte bakmayı ise hiçbir şema ifade edemez.

**Hata mesajları kime yazıldı?** Adım 8'de bu hatalar LLM'e "şunları düzelt" diye geri verilecek (repair retry).
Bu yüzden şema hatalarından özet satırlarını ("altımda bir şey bozuk") filtreledik.
Bozuk bir örnekte 7 satır, 3 asıl hataya indi.

**Türkçe normalizasyon:** Alıntı karşılaştırması `tr-TR` kültürüyle küçük harfe çeviriyor (İ→i, I→ı) ve noktalamayı atıyor.
Model "İYİ GÜNLER" yazsa da "iyi günler," ile eşleşiyor. Normalizasyonu bilinçli olarak sıkı tuttuk.
STT'nin kelime hatalarını tolere eden bulanık eşleşmeye (fuzzy match) Adım 8'de karar vereceğiz.

### Sözleşme kayması (contract drift) testleri
Aynı bilgi üç yerde yaşıyor: şema dosyası, C# tipleri ve `RubrikV1`. Biri değişip diğerleri unutulursa sistem sessizce bozulur. Bunu üç testle engelliyoruz:
- Şemadaki kriter listesi = rubrikteki kriter listesi
- Şemadaki `durum` değerleri = C# `KriterDurumu` enum'u
- Örnek JSON → C# tipi → JSON dönüşümünden sonra sonuç hâlâ şemaya uyuyor

### Örnek çağrı
`tests/.../Ornekler/transkript-kart-kaybi.json`: Kart kaybı bildiren müşteri. Temsilci her şeyi doğru yapıyor,
tek bir şey hariç: kartı kapatmak için **kart şifresini istiyor**. Puan hesabı:

```
Uygulanabilir ağırlık = 100 − yanıltıcı satış (10) − şikâyet (5) = 85
Uygun ağırlık         = 85 − hassas veri (20)                  = 65
Puan = 65 / 85 = %76,5   →   kritik ihlal var   →   BAŞARISIZ
```

### Testler: 33 test geçti
- Rubrik (4): Ağırlık toplamı 100, id'ler benzersiz, koşullar yazılı.
- Şema (9): 1 geçerli örnek, 5 bozma türü, 3 kayma testi.
- Anlamsal doğrulama (10), puanlama (7), Adım 1'den sağlık kontrolleri (3).
- **Mutasyon kontrolü:** Eşik karşılaştırmasını bilerek `>=` yerine `>` yaptık ve sınır testi hemen kırıldı.
  Yani testler gerçekten bir şeyi koruyor, süs değil.

### Kendini test et
1. LLM'den doğrudan 0–100 arası puan istesek ne kaybederiz? En az iki neden say.
2. `gerekce` alanını `durum`dan sonraya koysaydık ne değişirdi?
3. "İhlal ise en az bir kanıt" kuralını neden JSON Schema'ya yazmadık?
4. Rubriğe yeni bir kriter eklersek hangi üç yeri güncellemeliyiz, ve unutursak hangi test bizi uyarır?
5. Örnek çağrıda temsilci kart şifresini istemeseydi puan ve karar ne olurdu?

---

## CI — Sürekli entegrasyon (2026-12-15)

### Kısaca
Her yüklemede GitHub boş bir bilgisayar açıyor, projeyi sıfırdan derliyor ve bütün testleri çalıştırıyor.
"Bende çalışıyor" sözünün yerine, herkesin görebildiği bir kanıt koyuyor.

### İş akışı (`.github/workflows/ci.yml`)
```
kodu al → .NET kur → paketleri indir → derle → birim testler → Postgres + Redis başlat → entegrasyon testi
```

### Kararlar ve nedenleri
- **Hızlı testler önce:** Birim testler altyapı istemez. Hata varsa konteynerleri beklemeden öğreniriz.
- **CI, geliştirmedeki `docker-compose.yml` dosyasını kullanıyor:** Ayrı bir veritabanı tarifi yazsaydık iki ortam zamanla ayrışırdı.
  pgvector'ü kuran SQL dosyası da bu sayede sınanıyor.
- **`--wait`:** Konteynerin başlaması, veritabanının hazır olması demek değildir. Bu seçenek sağlık kontrolü geçene kadar bekler.
  Böylece "bazen geçen bazen kalan" testler oluşmaz.
- **`global.json`:** Kendi makinemiz ve CI aynı .NET SDK çizgisini kullanır.
- **`permissions: contents: read`:** İş akışı depoya yazamaz. Ele geçirilen bir paketin yapabileceği zarar azalır.
- **`concurrency`:** Arka arkaya yüklemede eski çalışma iptal edilir.

### Ölçülen
53 saniye: 32 birim testi (6 sn) ve 1 entegrasyon testi (0,5 sn), hepsi geçti.
Geliştirme Windows'ta, CI Linux'ta. Türkçe harf dönüşümleri ve dosya yolları iki sistemde de çalışıyor.

### Kendini test et
1. CI yeşilse kodun hatasız olduğunu söyleyebilir miyiz? Neyi garanti eder, neyi etmez?
2. `--wait` olmasaydı hangi test, neden ara sıra kalırdı?
3. CI (sürekli entegrasyon) ile CD (sürekli yayın) arasındaki fark ne?

### Alıştırma
Yeni bir dalda `Puanlayici.cs` içindeki `>=` işaretini `>` yap, yükle ve pull request aç. CI'nın kırmızıya döndüğünü gör, günlükten hangi testin kaldığını bul, sonra PR'ı birleştirmeden kapat.
