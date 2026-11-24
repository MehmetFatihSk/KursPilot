# KursPilot — Proje Planı

## Teknolojiler
- Visual Studio 2026, C#, .NET 10, Windows Forms
- DevExpress WinForms (arayüz katmanı)
- SQLite + Entity Framework Core (Code-First) — sunucu kurulumu gerektirmez, Windows ARM dahil her Windows'ta çalışır
- Yapay zekâ: `IAiServisi` arayüzü + Google Gemini API (HttpClient)
- GitHub

## Çözüm (Solution) yapısı — Katmanlı mimari

```
SurucuKursu.slnx
├── SurucuKursu.Entities      → Varlık sınıfları (Kursiyer, Egitmen, Arac, ...)
├── SurucuKursu.DataAccess    → DbContext, yapılandırmalar, örnek veriler, Repository<T>, Migrations
├── SurucuKursu.Business      → Servisler, iş kuralları, yetkilendirme, yapay zekâ servisleri
└── SurucuKursu.UI            → DevExpress WinForms formları
```
Bağımlılık yönü: UI → Business → DataAccess → Entities (UI veritabanını doğrudan görmez).

## Veritabanı tasarımı

| Tablo | Alanlar | İlişki |
|---|---|---|
| **EhliyetSiniflari** | Id, Kod (B, A2, C), Aciklama, GerekliDireksiyonSaati, Ucret | 1–N Kursiyer, 1–N Arac |
| **Kursiyerler** | Id, TcNo, Ad, Soyad, Telefon, Email, DogumTarihi, KayitTarihi, Durum, EhliyetSinifiId | N–1 EhliyetSinifi |
| **Egitmenler** | Id, TcNo, Ad, Soyad, Telefon, Email, IseBaslamaTarihi, Aktif | |
| **Araclar** | Id, Plaka, Marka, Model, Yil, VitesTipi, SonBakimTarihi, Aktif, EhliyetSinifiId | N–1 EhliyetSinifi |
| **DireksiyonDersleri** | Id, KursiyerId, EgitmenId, AracId, BaslangicZamani, SureDakika, Durum, Performans (1–5), EgitmenNotu | N–1 Kursiyer / Egitmen / Arac |
| **Sinavlar** (TPH) | Id, KursiyerId, Tarih, DenemeNo, Tur (discriminator) + Teorik: DogruSayisi / Direksiyon: AracId, Gecti (sınav görevlisinin kararı), HataNotlari | N–1 Kursiyer, N–1 Arac |
| **Odemeler** | Id, KursiyerId, Tutar, Tarih, OdemeTipi (Nakit/Kart/Havale), Aciklama | N–1 Kursiyer |
| **Kullanicilar** | Id, KullaniciAdi, SifreHash, Rol (Yonetici/Sekreter/Egitmen/Kursiyer), Aktif, EgitmenId?, KursiyerId? | N–1 Egitmen, N–1 Kursiyer (kişi başına en fazla 1 hesap) |

Tüm tablolarda ayrıca `OlusturmaTarihi` bulunur. Sınavın başarı durumu ve teorik sınav puanı saklanmaz, hesaplanır.

## OOP kavramlarının yerleri (rapor için)
| Kavram | Nerede |
|---|---|
| Soyut sınıf + kalıtım | `BaseEntity` → `Kisi` (soyut) → `Kursiyer`, `Egitmen`; `Sinav` (soyut) → `TeorikSinav`, `DireksiyonSinavi`; `ServisBase<T>`, `AsistanBase`, `KisiConfiguration<T>` |
| Çok biçimlilik | `Sinav.BasariliMi()` her sınav türünde farklı (teorik: 50 sorudan puan ≥ 70; direksiyon: sınav görevlisinin geçti/kaldı kararı); `Kisi.RolAdi`; servislerde `override` edilen kontrol adımları |
| Kapsülleme | Property'lerde doğrulama (`Dogrula`: T.C. algoritması, telefon, plaka, aralıklar); `Oturum` yalnızca okunur, `internal` constructor |
| Interface | `IRepository<T>`, `IServis<T>`, `IAiServisi`, `IEntityTypeConfiguration<T>` |
| Generic | `Repository<T> where T : BaseEntity`, `ServisBase<T>`, `KisiConfiguration<T> where T : Kisi` |
| Koleksiyonlar | `ICollection<>` navigasyonları, LINQ; `Dictionary<KullaniciRolu, HashSet<Yetki>>` (yetki matrisi), `Dictionary<string,int>` (ehliyet yaşları), `List<SohbetMesaji>` (sohbet geçmişi) |
| İstisna yönetimi | `DogrulamaException`, `IsKuraliException` → `YetkisizIslemException`, `YapayZekaException`; `DbUpdateException` ve HTTP hataları Türkçe mesaja çevrilir; UI'da try/catch + XtraMessageBox |
| Tasarım desenleri | Template Method (`ServisBase`), Repository, Factory (`YapayZekaFabrikasi`), Null Object (`YapilandirilmamisAiServisi`), Facade (`Servisler`) |

## İş kuralları
- Aynı eğitmen, araç veya kursiyer aynı saatte iki derse atanamaz (çakışma kontrolü).
- Teorik sınavı geçmeyen kursiyer direksiyon sınavına giremez.
- Tamamlanan direksiyon saati sınıfın gerektirdiğinden azsa veya kurs borcu varsa direksiyon sınavı açılamaz.
- Her sınav türü için en fazla 4 hak; deneme numarası otomatik verilir; geçilen sınav tekrar girilemez.
- Ödeme kalan borcu aşamaz; kalan borç otomatik hesaplanır.
- Ehliyet sınıfına göre yaş kontrolü (B/A2: 17+, C: 20+ kayıt; ehliyet yaşından en fazla 1 yıl önce).
- Geçmişi olan kayıt silinmez: kursiyer "Ayrıldı", eğitmen/araç "Pasif" yapılır.

## Roller ve yetkiler (rol tabanlı yetkilendirme)
Kurallar `Business/Common/Yetki.cs` içindeki `YetkiMatrisi`nde tek yerde tanımlıdır; servisler her işlemde kontrol eder,
arayüz yetkisiz menüleri gizler.

| Özellik | Yönetici | Sekreter | Eğitmen | Kursiyer |
|---|:-:|:-:|:-:|:-:|
| Kursiyer kayıt/düzenleme | ✅ | ✅ | görüntüleme | ❌ |
| Ders planlama | ✅ | ✅ | kendi dersleri (görüntüleme) | kendi dersleri (görüntüleme) |
| Ders tamamlama + performans/not | ✅ | ❌ | yalnızca kendi dersleri | ❌ |
| Sınav sonucu girişi | ✅ | ✅ | ❌ | kendi sonuçları (görüntüleme) |
| Ödeme alma | ✅ | ✅ | ❌ | kendi borcu (görüntüleme) |
| Eğitmen / araç / ehliyet sınıfı yönetimi | ✅ | görüntüleme | görüntüleme | ❌ |
| Kullanıcı yönetimi | ✅ | ❌ | ❌ | ❌ |
| Dashboard ve raporlar | ✅ | ✅ | ❌ | ❌ |
| AI Kursiyer Değerlendirme | ✅ | ❌ | yalnızca ders verdiği kursiyerler | ❌ |
| AI Trafik Asistanı | ✅ | ✅ | ✅ | ✅ |

- Kursiyer, kullanıcı adı olarak **T.C. Kimlik No** ile giriş yapar.
- İlk açılışta kullanıcı yoksa "ilk yöneticiyi oluştur" ekranı gelir (varsayılan şifre kodda yoktur).
- Son aktif yönetici silinemez/pasif yapılamaz; kişi kendi hesabını silemez.

## Yapay zekâ özellikleri
1. **Kursiyer değerlendirmesi:** Ders performansları, eğitmen notları ve sınav geçmişinden gelişim raporu. Modele yalnızca anonim veri gönderilir (ad, T.C., telefon gönderilmez).
2. **Trafik Asistanı:** Yalnızca trafik ve ehliyet konularında soru-cevap. Konu dışı sorular sistem talimatı ve `[KONU_DISI]` işaretiyle reddedilir; soru sayısı ve uzunluğu sınırlıdır.

## Ekranlar (DevExpress)
Genel görünüm: WXI teması; `RibbonForm` + `RibbonControl` (rolüne göre görünen sayfalar) + `DocumentManager` (sekmeli ekranlar);
listelerde `GridControl` (arama, filtre, gruplama, Excel/PDF dışa aktarma), kayıt formlarında `LayoutControl`.

| Ekran | DevExpress bileşeni | Roller |
|---|---|---|
| Giriş + ilk yönetici oluşturma | `XtraForm` | Herkes |
| Kursiyerler (liste + kart) | `GridControl`, `LayoutControl` | Yönetici, Sekreter (Eğitmen: görüntüleme) |
| Eğitmenler / Araçlar / Ehliyet sınıfları | `GridControl` | Yönetici (diğer personel: görüntüleme) |
| Ders takvimi | `SchedulerControl` | Yönetici, Sekreter; Eğitmen kendi dersleri |
| Ders değerlendirme (tamamla, puan, not) | `RatingControl`, `MemoEdit` | Yönetici, Eğitmen |
| Sınavlar | `GridControl` + form | Yönetici, Sekreter |
| Ödemeler | `GridControl` + form | Yönetici, Sekreter |
| Dashboard | `ChartControl`, `TileControl` | Yönetici, Sekreter |
| Raporlar (ödeme dökümü, eğitmen ders yükü) | `XtraReports` | Yönetici, Sekreter |
| Trafik Asistanı (sohbet) | `MemoEdit` / sohbet görünümü | Herkes |
| Kursiyer Değerlendirme | `MemoEdit` | Yönetici, Eğitmen |
| Kursiyer paneli (kendi dersleri, sınavları, borcu) | `TileControl`, `GridControl` | Kursiyer |
| Kullanıcı yönetimi | `GridControl` | Yönetici |

## Yol haritası
1. ✅ Solution iskeleti, varlık sınıfları
2. ✅ Veri erişim katmanı: DbContext, Fluent API, örnek veriler, generic repository
3. ✅ İş katmanı: servisler, iş kuralları, rol tabanlı yetkilendirme
4. ✅ Yapay zekâ katmanı: Gemini istemcisi, Trafik Asistanı, Kursiyer Değerlendirici
5. Derleme, ilk migration, doğrulama
6. DevExpress: giriş ekranı, rol bazlı ana form
7. CRUD ekranları, ders takvimi, sınav ve ödeme ekranları
8. Yapay zekâ ekranları, kursiyer paneli
9. Dashboard, raporlar, dışa aktarma
10. Test, README, ekran görüntüleri, yazılı rapor

## Yayımlama
Uygulama, .NET kurulumu gerektirmeyen tek klasör olarak yayımlanabilir:
```
dotnet publish src/SurucuKursu.UI -c Release -r win-x64 --self-contained -o publish
```
ARM işlemcili Windows (ör. sanal makine) için `-r win-arm64` kullanılır. `appsettings.json` dosyası `publish` klasörüne ayrıca kopyalanır.
