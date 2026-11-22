# KursPilot — Windows'ta Başlangıç

## A) Önce kendin yap (bir kez)
1. **Visual Studio 2026** kur → kurulumda **".NET masaüstü geliştirme"** iş yükünü seç.
2. **Git for Windows** (git-scm.com) ve **GitHub Desktop** kur; GitHub Desktop'ta kendi hesabınla giriş yap.
3. **Claude masaüstü uygulamasını** (claude.ai/download) kur ve giriş yap.
4. GitHub Desktop → **File → Clone repository** → `KursPilot` → **Clone**.
5. Klonlanan klasörde `src\SurucuKursu.UI\appsettings.example.json` dosyasını kopyalayıp adını `appsettings.json` yap.
   İçindeki `"ApiAnahtari": ""` alanına Gemini API anahtarını yaz (aistudio.google.com → Get API key).
   ⚠️ Faturalandırma (billing) açma, kart bilgisi girme. Bu dosya repoya gitmez.
6. Claude uygulamasında **Code** sekmesini aç → klasör olarak klonladığın `KursPilot` klasörünü seç.
7. Aşağıdaki B bölümündeki metni ilk mesaj olarak yapıştır.

## B) Claude'a ilk mesaj (kopyala–yapıştır)

```text
Merhaba. Bu, Nesne Tabanlı Programlama dersi için bireysel dönem projem: KursPilot – Yapay Zekâ Destekli Sürücü Kursu Yönetim Sistemi (C#, .NET 10, WinForms, DevExpress, EF Core + SQLite, Google Gemini).

Projeye başka bir bilgisayarda başladım. Önce CLAUDE.md ve PLAN.md dosyalarını oku; kurallar, mimari, veritabanı, roller, ekran planı ve yol haritası orada.

Durum: Entities, DataAccess, Business ve YapayZeka katmanları yazıldı ama .NET SDK olmayan bir bilgisayarda yazıldığı için kod henüz HİÇ DERLENMEDİ. Arayüz sadece boş bir AnaForm. appsettings.json dosyasını oluşturdum.

Senden ilk istediklerim, sırayla:
1. dotnet build çalıştır, çıkan hataları düzelt ve neyi neden düzelttiğini kısaca anlat.
2. dotnet-ef aracı yoksa kur; IlkOlusturma adıyla ilk migration'ı oluştur.
3. Uygulamayı çalıştır; veritabanının %LOCALAPPDATA%\KursPilot\kurspilot.db konumunda oluştuğunu ve örnek verilerin yüklendiğini doğrula.
4. Mümkünse Gemini bağlantısını küçük bir denemeyle kontrol et (Trafik Asistanı'na trafikle ilgili bir soru ve konu dışı bir soru sorarak).
5. Bunlar bitince bana commit mesajı öner; commit'i ve push'u ben GitHub Desktop'tan yapacağım.

Kurallar:
- Adım adım ilerle ve yazdığın kodu kısaca açıkla; demoda projeyi ben anlatacağım.
- Commit mesajlarına Co-Authored-By veya "Generated with Claude" gibi hiçbir yapay zekâ imzası ekleme.
- appsettings.json, API anahtarı ve .db dosyaları asla repoya girmesin.
- Gemini'de faturalandırma açılmayacak; bana ücret çıkmamalı. Modele kişisel veri (ad, T.C., telefon) gönderilmez.

Derleme ve doğrulama bitince PLAN.md'deki "Ekranlar" planına göre DevExpress arayüzüne geçeceğiz. DevExpress'i kurmadan önce bana haber ver; 30 günlük deneme süresi kurduğum gün başlıyor ve demonun bu süre içinde kalması gerekiyor.
```

## C) Çalışırken hatırlatmalar
- Her adımdan sonra GitHub Desktop'ta **commit → Push origin** yap. Farklı günlerde küçük commit'ler, föyün istediği "süreç içinde gelişim"i gösterir.
- Commit öncesi Changes listesinde `appsettings.json` ve `.db` dosyası **olmamalı**.
- Mac'teki kopyada çalışacaksan önce **Fetch origin → Pull** yap.
- Repo teslime kadar **private**; teslimde: GitHub → Settings → General → Danger Zone → Change visibility → Public.
- Yazılı raporda yapay zekâ kullanımını belirt (föy şartı): kod yardımı için Claude, uygulama özelliği olarak Google Gemini.
