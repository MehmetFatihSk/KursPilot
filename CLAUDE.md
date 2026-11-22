# KursPilot — Geliştirme notları

Nesne Tabanlı Programlama dersi dönem projesi: **KursPilot – Yapay Zekâ Destekli Sürücü Kursu Yönetim Sistemi**.
Kod/namespace adı `SurucuKursu`. Mimari, veritabanı, roller, ekran planı ve yol haritası: `PLAN.md`.

## Durum
- Entities, DataAccess, Business ve YapayZeka katmanları yazıldı.
- Arayüz henüz iskelet hâlinde (boş `AnaForm`); DevExpress ekranları `PLAN.md` → "Ekranlar" bölümüne göre yapılacak.
- Sıradaki adım: `dotnet build`, ilk migration (`IlkOlusturma`), uygulamanın açılıp örnek verileri yüklediğinin doğrulanması.

## Proje kuralları
- C# + Windows Forms (.NET 10), arayüzde **DevExpress** bileşenleri.
- Veritabanı: SQLite + EF Core. Dosya: `%LOCALAPPDATA%\KursPilot\kurspilot.db`.
  Uygulama açılışta `Servisler.VeritabaniniHazirla()` ile migration'ları uygular ve veritabanı boşsa örnek verileri (tarihleri bugüne göre) yükler.
  SQLite kısıtları: decimal üzerinde SQL tarafında Sum/OrderBy/karşılaştırma yapılamaz; Türkçe büyük/küçük harf duyarsız arama C# tarafında yapılır.
- Bağlantı dizesi / API anahtarı / şifre repoya girmez → `src/SurucuKursu.UI/appsettings.json` (gitignore'da), şablon `appsettings.example.json`.
- Yapay zekâ: Google Gemini ücretsiz katman. Modele kişisel veri (ad, T.C., telefon) gönderilmez.
- OOP kavramları görünür olmalı (`PLAN.md` → "OOP kavramlarının yerleri").

## Mimari
`Entities` → `DataAccess` (DbContext, Fluent API, örnek veriler, `Repository<T>`) → `Business` (`ServisBase<T>` template method, servisler, `Servisler` giriş noktası, `YapayZeka/`) → `UI` (DevExpress).
UI yalnızca `Business` katmanını kullanır (`using var servisler = new Servisler(oturum);`), DbContext'i doğrudan görmez.
Roller: Yönetici, Sekreter, Eğitmen, Kursiyer. Yetkiler `YetkiMatrisi`nde; servisler `YetkiGerekli(...)` ile kontrol eder (`YetkisizIslemException`). Oturum yalnızca `KullaniciServisi.GirisYap` ile oluşur.
Hatalar: `DogrulamaException` (entity setter'ları), `IsKuraliException` (servisler), `YapayZekaException` → UI'da yakalanıp `XtraMessageBox` ile gösterilir.

## Komutlar (solution klasöründe)
```
dotnet build
dotnet ef migrations add <Ad> --project src/SurucuKursu.DataAccess --startup-project src/SurucuKursu.UI
dotnet ef database update --project src/SurucuKursu.DataAccess --startup-project src/SurucuKursu.UI
```

## Çalışma şekli
- Adım adım ilerle ve yazılan kodu kısaca açıkla. Her adımın sonunda bir commit mesajı öner; commit'i geliştirici atar.
- Commit mesajlarına ve PR açıklamalarına yapay zekâ imzası (`Co-Authored-By: ...`, "Generated with ..." vb.) eklenmez.
- Türkçe adlandırma ve mevcut yorum yoğunluğu korunur; arayüz metinleri Türkçe.
- DevExpress arayüzü mümkün olduğunca kodla kurulur (designer'a bağımlılığı azaltır).
- Commit öncesi `git status` ile `appsettings.json` ve `.db` dosyalarının listede olmadığı kontrol edilir.
