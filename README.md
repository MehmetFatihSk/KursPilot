# 🚗 KursPilot

**Yapay Zekâ Destekli Sürücü Kursu Yönetim Sistemi**

Nesne Tabanlı Programlama dersi dönem projesi. Bir sürücü kursunun kursiyer, eğitmen, araç, direksiyon dersi, sınav ve ödeme süreçlerini yöneten, yapay zekâ destekli bir Windows masaüstü uygulaması.

> 🚧 Geliştirme aşamasında.

## Kullanılan Teknolojiler
- C# / .NET 10, Windows Forms
- DevExpress WinForms bileşenleri
- SQLite + Entity Framework Core
- Yapay zekâ: Google Gemini API (trafik asistanı, kursiyer değerlendirme)

## Proje Yapısı
| Proje | Görev |
|---|---|
| `SurucuKursu.Entities` | Varlık (entity) sınıfları ve enum'lar |
| `SurucuKursu.DataAccess` | Veritabanı erişimi (EF Core, repository) |
| `SurucuKursu.Business` | İş kuralları, doğrulama, yapay zekâ servisi |
| `SurucuKursu.UI` | DevExpress arayüzü |

## Kurulum ve Çalıştırma
Gereksinimler: Windows, Visual Studio 2026 (.NET masaüstü geliştirme iş yükü). Ayrı bir veritabanı sunucusu kurmak gerekmez.

1. Repoyu klonlayın.
2. `src/SurucuKursu.UI/appsettings.example.json` dosyasını aynı klasöre `appsettings.json` adıyla kopyalayın.
   (Bu dosya gizli bilgiler içerdiği için repoda yoktur.)
3. EF Core araçlarını kurun ve veritabanını oluşturun (solution klasöründe):
   ```bash
   dotnet tool install --global dotnet-ef
   dotnet ef database update --project src/SurucuKursu.DataAccess --startup-project src/SurucuKursu.UI
   ```
   (İsteğe bağlı: uygulama ilk açılışta veritabanını zaten kendisi oluşturur.)
4. `SurucuKursu.slnx` dosyasını Visual Studio ile açıp `SurucuKursu.UI` projesini çalıştırın.

## Veritabanı
SQLite üzerinde, EF Core Code-First ile oluşturulur. Veritabanı dosyası `%LOCALAPPDATA%\KursPilot\kurspilot.db` konumundadır; uygulama ilk açılışta dosyayı oluşturur ve veritabanı boşsa demo için örnek verileri (tarihleri bugüne göre) yükler. Tablolar: `EhliyetSiniflari`, `Kursiyerler`, `Egitmenler`, `Araclar`, `DireksiyonDersleri`, `Sinavlar` (Teorik ve Direksiyon sınavları tek tabloda, TPH), `Odemeler`, `Kullanicilar`.
