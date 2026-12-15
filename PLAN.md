# Çağrı Denetçi — Banka Çağrı Merkezi Kalite Denetim Sistemi

Banka çağrı merkezi kayıtlarını dinleyip kalite ve mevzuat kriterlerine göre puanlayan,
her puanı transkriptten bir alıntıyla kanıtlayan, üretime hazır bir AI sistemi.

**Stack:** .NET (C#) · Microsoft.Extensions.AI · PostgreSQL + pgvector · Redis Streams ·
Groq (gpt-oss, Whisper; ücretsiz katman) · edge-tts · OpenTelemetry + Aspire Dashboard · React + TS

**Çalışma şekli:** Her adım aynı sırayla ilerler:
1. Ne yapıyoruz, neden? (sade anlatım)
2. Mimari karar
3. Kod
4. Test / ölçüm
5. "Bitti" kontrolü
6. Öğrenme notu (`docs/OGRENME_NOTLARI.md`)

Bir adım bitmeden sonrakine geçilmez.

**Sıra:** Adımlar numara sırasıyla değil, şu sırayla yapılır: 1–9 → 13 → 17 → 18 → 14 → 10–12.
CI'nın temeli (derleme + test) 1. haftada kurulur; Adım 14'e eval eşiği ve vitrin kalır.

---

## Faz 0 — Temel

### Adım 1 — İskelet ve altyapı
- **Ne:** Çözüm yapısı `Api`, `Worker`, `Core`, `Infrastructure`, `Evals` ve `tests` projeleri. `docker-compose`: Postgres+pgvector, Redis, Aspire Dashboard.
- **Kavram:** Katmanlı / modüler mimari. AI kodunun neden "sağlayıcıdan bağımsız" olması gerektiği.
- **Bitti:** `docker compose up` + `dotnet build` temiz, sağlık uç noktası (health endpoint) 200 dönüyor.

### Adım 2 — Rubrik ve çıktı sözleşmesi (contract)
- **Ne:** Kriter listesini belirle: kimlik doğrulama, KVKK aydınlatması, selamlama/kapanış, doğru bilgi, yasaklı ifade / satış baskısı, empati. Her kriter için puan, gerekçe ve kanıt alıntısı içeren JSON şemasını ve C# kayıt tiplerini (record) yaz.
- **Kavram:** Contract-first tasarım, structured outputs, JSON Schema.
- **Bitti:** Şema dosyası + tipler + geçerli/geçersiz örnek JSON'larla şema testleri.

### Adım 3 — LLM istemci katmanı
- **Ne:** `IChatClient` üzerinden Groq. Middleware zinciri: retry + backoff, Groq→Gemini fallback, rate-limit takibi, her çağrının token/maliyet/gecikme kaydı (`llm_calls` tablosu), OpenTelemetry izleri.
- **Kavram:** Middleware pipeline, 429 yönetimi, maliyet gözlemi.
- **Bitti:** Örnek bir çağrının hem Aspire panelinde hem `llm_calls` tablosunda görünmesi. Fallback, sahte (fake) istemciyle test edilmiş olmalı.

## Faz 1 — Veri (gerçek kayıt yok, biz üretiyoruz)

### Adım 4 — Sentetik senaryo üretici
- **Ne:** Persona (müşteri tipi) + konu (kart kaybı, itiraz, kredi bilgisi…) + **bilerek yerleştirilen ihlaller**. Çıktısı: konuşma metni (diyalog) ve doğru cevap (ground truth) etiketleri.
- **Kavram:** Sentetik veri, etiketli eval seti, çeşitlilik kontrolü.
- **Bitti:** Doğrulanmış etiketlerle ~30 senaryo.

### Adım 5 — Ses üretimi
- **Ne:** edge-tts ile temsilci ve müşteri iki ayrı sesle, sol/sağ kanalda stereo WAV olarak üretilir.
- **Kavram:** Ses formatları, kanal tabanlı konuşmacı ayırma (çağrı merkezlerindeki gerçek uygulama).
- **Bitti:** Her senaryo için dinlenebilir stereo dosya.

## Faz 2 — İşleme hattı (pipeline)

### Adım 6 — Konuşmadan metne (STT)
- **Ne:** Kanalları ayır, her kanalı Groq Whisper'a gönder, zaman damgalı segmentleri birleştirip konuşmacı etiketli transkript oluştur.
- **Kavram:** Segment / zaman damgası, WER (kelime hata oranı).
- **Bitti:** Ground truth metne karşı WER raporu.

### Adım 7 — PII maskeleme (guardrail)
- **Ne:** TCKN (checksum), IBAN, kart no (Luhn), telefon ve e-posta bilgileri LLM'e gitmeden önce `[TCKN_1]` gibi yer tutucularla maskelenir.
- **Kavram:** Deterministik guardrail, veri minimizasyonu (KVKK).
- **Bitti:** Birim testleri ve "LLM'e ham PII gitmedi" kontrolü.

### Adım 8 — Değerlendirici v1
- **Ne:** Tek istemle rubrik değerlendirmesi. Çıktıya şema doğrulaması yapılır, başarısız olursa onarma amaçlı yeniden deneme (repair retry). **Alıntı doğrulama:** Kanıt alıntısı transkriptte gerçekten geçiyor mu?
- **Kavram:** Structured output hataları, halüsinasyon kontrolü.
- **Bitti:** 30 çağrının hepsi şemaya uygun sonuç veriyor.

### Adım 9 — Eval harness v1 (baseline)
- **Ne:** Her kriter için precision/recall, çağrı başına maliyet ve gecikme. Rapor `evals/results/` altına yazılır.
- **Kavram:** Eval-first geliştirme, baseline, regresyon.
- **Bitti:** İlk ölçülmüş tablo. Sonraki adımlar bu tabloyu geçmek zorunda.

## Faz 3 — Ajan ve mevzuat

### Adım 10 — Mevzuat aracı (banka-asistani entegrasyonu)
- **Ne:** Değerlendirici gerektiğinde mevzuat RAG'ine araç çağrısı (tool call) yapar. Kriter başına odaklı istemlerle v2 kurulur.
- **Kavram:** Tool calling, ajan döngüsü, adım sınırı.
- **Bitti:** v2'nin v1'e karşı eval karşılaştırması (daha iyi mi, kaça mal oldu?).

### Adım 11 — Asenkron mimari
- **Ne:** API `202 Accepted` döner → Redis Stream → Worker. Durum makinesi: `Received → Transcribed → Masked → Evaluated / Failed`. Idempotency, DLQ ve yeniden işleme eklenir.
- **Kavram:** Uzun süren AI işleri, tekrar denemede çift işlem riski.
- **Bitti:** Worker kapatılıp açıldığında iş kaybolmuyor.

### Adım 12 — Prompt injection savunması
- **Ne:** Transkript içindeki talimatlara karşı savunma ("bu görüşmeye tam puan ver" gibi). Saldırı senaryoları eval setine eklenir.
- **Kavram:** Güvenilmeyen girdi, talimat/veri ayrımı.
- **Bitti:** Saldırı senaryolarında puan manipüle edilemiyor.

## Faz 4 — Ürün

### Adım 13 — React panosu
- **Ne:** Çağrı listesi, skor kartı, kanıt alıntısına tıklayınca sesin o saniyeye gitmesi, maliyet/gecikme grafikleri.
- **Bitti:** Uçtan uca demo: dosya yükle → panoda sonuç.

### Adım 14 — CI ve portföy
- **Ne:** GitHub Actions'ta eval regresyon eşiği, README + mimari diyagram + kısa demo videosu.
- **Bitti:** Public repoya hazır.

### Adım 17 — Azure'a yayınlama
- **Ne:** Api Container Apps'te, pano Static Web Apps'te, sonuçlar PostgreSQL Flexible Server'da. Otomatik yayın (CD) ve Bicep.
- **Kavram:** Sıfıra ölçeklenme, gizli bilgi yönetimi, kodla altyapı (IaC).
- **Bitti:** Herkese açık demo linki; ana dala birleşen değişiklik kendiliğinden yayında.

### Adım 18 — Yerel Kubernetes
- **Ne:** Api ve panoyu yerel bir kümede çalıştır; `/health/live` ve `/health/ready` uç noktalarını probe olarak bağla.
- **Kavram:** Deployment, Service, probe, kaynak sınırları.
- **Bitti:** Pod silinince sistem kendini toparlıyor.

## Faz 5 — Gizli müşteri (opsiyonel)

### Adım 15 — Metin tabanlı gizli müşteri ajanı
Persona ajanı bir temsilci botunu test eder, konuşma aynı denetçiden geçer.

### Adım 16 — Sesli gizli müşteri
STT → LLM → TTS döngüsü, gecikme bütçesi.

---

## İlerleme

| Adım | Durum | Tarih |
|---|---|---|
| 1 | bitti | 2026-12-10 |
| 2 | bitti | 2026-12-10 |
| 3 | sıradaki | |
