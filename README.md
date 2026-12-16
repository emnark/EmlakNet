# EmlakNet

**Gazi Üniversitesi — Bilgisayar Mühendisliği Bölümü**  
**BM-201 İleri Programlama Laboratuvarı Dönem Projesi**

EmlakNet, C# (.NET 8) ve ML.NET kullanarak geliştirdiğimiz konut ilan yönetimi, harita tabanlı arama, yan yana karşılaştırma ve akıllı fiyat tahmin platformudur.

## Proje Hakkında

Konut ilanlarında fiyatların çoğunlukla tahmine dayalı yazılması alıcı ve satıcı için doğru piyasa değerini görmeyi zorlaştırıyor. Bu projede klasik bir emlak ilan sitesine ek olarak, doğrudan C# ortamında (ML.NET ile) eğittiğimiz regresyon modelini sisteme bağladık. Böylece kullanıcılar:

- Şehir, ilçe, oda sayısı, metrekare, fiyat ve ısıtma tipine göre ilan filtreleyebiliyor,
- İlanların konumlarını Leaflet.js haritası üzerinde inceleyebiliyor ve yeni ilan eklerken haritadan konum seçebiliyor,
- Evin özelliklerini girerek ML.NET modelinden anlık adil piyasa değeri, alt/üst güven aralığı ve tahmini kira bilgisi alabiliyor,
- Seçtiği 2–4 ilanı teknik özellikleri ve fiyat/performans skoruna göre yan yana karşılaştırabiliyor,
- İlçe bazlı ortalama fiyat, m² birim fiyat ve fırsat ilan oranlarını Bölgesel Analiz ekranından görebiliyor.

## Proje Ekibi ve Görev Dağılımı

- **Mehmet Emin ARIK** — Proje mimarisi, EF Core (Code-First) veritabanı modelleri, LocalDB migration, ASP.NET Core Identity ile rol tabanlı giriş/kayıt, e-posta doğrulama ve Admin rol yönetimi
- **Nihan BAŞ** — Konut veri setinin hazırlanması, ML.NET pipeline (One-Hot Encoding), regresyon algoritmalarının karşılaştırılması (LightGBM, FastTree, SDCA, L-BFGS), `housing_price_model.zip` üretimi ve `PredictionEnginePool` ile web entegrasyonu
- **Efe Serdar KAPLAN** — İlan CRUD işlemleri, çok kriterli LINQ filtreleme, 81 il/ilçe veri servisi, REST API uç noktaları ve Leaflet.js harita entegrasyonu
- **Ömer COŞAR** — Yan yana ilan karşılaştırma ve fiyat/performans skorlama algoritması, bölgesel istatistik servisi, xUnit birim testleri ve Postman API test koleksiyonu

## Kullanılan Teknolojiler

- **Backend:** C# (.NET 8), ASP.NET Core MVC & Web API
- **Veritabanı:** MS SQL Server LocalDB, Entity Framework Core (Code-First)
- **Kimlik Doğrulama:** ASP.NET Core Identity (Admin, Danisman, Uye rolleri)
- **Makine Öğrenmesi:** ML.NET (`Microsoft.ML`, `Microsoft.ML.LightGbm`, `Microsoft.Extensions.ML` / `PredictionEnginePool`)
- **Arayüz & Harita:** HTML5, CSS3, Bootstrap 5, JavaScript, Leaflet.js
- **Test:** xUnit (27 birim testi), Postman

## Klasör Yapısı

```text
EmlakNet/
├── EmlakNet.Web/        # ASP.NET Core MVC + Web API uygulaması
├── EmlakNet.MLTrainer/  # ML.NET model eğitimi ve değerlendirme konsol uygulaması
├── EmlakNet.Tests/      # xUnit birim testleri
├── docs/                # Postman API test koleksiyonu
└── EmlakNet.sln
```

## Kurulum ve Çalıştırma

1. Repoyu klonlayın ve `EmlakNet.sln` dosyasını **Visual Studio 2022** ile açın.
2. Başlangıç projesi olarak `EmlakNet.Web` seçili olsun.
3. **Package Manager Console** üzerinden veritabanını oluşturun:
   ```powershell
   Update-Database
   ```
4. `F5` ile uygulamayı başlatın. İlk açılışta roller, demo hesaplar ve örnek ilanlar otomatik olarak veritabanına eklenir.
5. Birim testlerini çalıştırmak için:
   ```powershell
   dotnet test
   ```

## Demo Hesaplar

- **Admin:** `admin@emlaknet.com` / `Emlak123!`
- **Danışman:** `danisman@emlaknet.com` / `Emlak123!`

## API Uç Noktaları

Postman koleksiyonu `docs/EmlakNet.postman_collection.json` dosyasında yer almaktadır.

- `GET /api/cities` — Şehir ve ilçe listesi
- `GET /api/listings` — Filtrelenebilir ilan ve harita verisi
- `POST /api/valuation/predict` — Girilen konut özelliklerine göre ML.NET fiyat tahmini
- `GET /api/analytics/regional` — Şehir/ilçe bazlı ortalama fiyat ve fırsat istatistikleri
