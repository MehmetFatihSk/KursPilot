using SurucuKursu.Entities.Entities;
using SurucuKursu.Entities.Enums;

namespace SurucuKursu.DataAccess.Seed;

/// <summary>
/// Veritabanı boşsa örnek kayıtlar ekler. Uygulama açılışında çalışır.
/// Tarihler bugüne göre hesaplanır; böylece uygulama hangi gün açılırsa açılsın
/// takvimde yaklaşan dersler, dashboard'da bu ayın verileri görünür.
/// Veriler iş kurallarıyla tutarlıdır: ör. Ece direksiyon sınavına girmeye uygundur,
/// Zeynep'in ise direksiyon saati henüz eksiktir.
/// (T.C. numaraları algoritmaya uygun üretilmiş test değerleridir.)
/// </summary>
public static class OrnekVeri
{
    /// <summary>Veritabanı boşsa örnek kayıtları yükler; dolu bir veritabanına dokunulmaz.</summary>
    public static void BosIseYukle(SurucuKursuDbContext db)
    {
        if (db.EhliyetSiniflari.Any())
            return;

        DateTime bugun = DateTime.Today;
        DateTime Gun(int gunFarki, int saat = 0) => bugun.AddDays(gunFarki).AddHours(saat);

        // --- Ehliyet sınıfları ---
        var b = new EhliyetSinifi { Kod = "B", Aciklama = "Otomobil", GerekliDireksiyonSaati = 16, Ucret = 28000m };
        var a2 = new EhliyetSinifi { Kod = "A2", Aciklama = "Motosiklet", GerekliDireksiyonSaati = 12, Ucret = 18000m };
        var c = new EhliyetSinifi { Kod = "C", Aciklama = "Kamyon", GerekliDireksiyonSaati = 20, Ucret = 40000m };

        // --- Eğitmenler ---
        var ahmet = new Egitmen { TcNo = "62601815964", Ad = "Ahmet", Soyad = "YILMAZ", Telefon = "05321112233", Email = "ahmet.yilmaz@surucukursu.com", IseBaslamaTarihi = new DateTime(2018, 3, 1) };
        var elif = new Egitmen { TcNo = "18301661332", Ad = "Elif", Soyad = "KAYA", Telefon = "05332223344", Email = "elif.kaya@surucukursu.com", IseBaslamaTarihi = new DateTime(2021, 9, 15) };
        var murat = new Egitmen { TcNo = "28609139020", Ad = "Murat", Soyad = "DEMİR", Telefon = "05443334455", IseBaslamaTarihi = new DateTime(2015, 6, 1) };

        // --- Araçlar (Honda'nın bakımı gecikmiş: "bakımı gelen araçlar" örneği) ---
        var egea = new Arac { Plaka = "34ABC123", Marka = "Fiat", Model = "Egea", Yil = 2023, VitesTipi = VitesTipi.Manuel, SonBakimTarihi = Gun(-90), EhliyetSinifi = b };
        var clio = new Arac { Plaka = "34DEF456", Marka = "Renault", Model = "Clio", Yil = 2024, VitesTipi = VitesTipi.Otomatik, SonBakimTarihi = Gun(-30), EhliyetSinifi = b };
        var honda = new Arac { Plaka = "34GHI789", Marka = "Honda", Model = "CBF 250", Yil = 2022, VitesTipi = VitesTipi.Manuel, SonBakimTarihi = Gun(-210), EhliyetSinifi = a2 };
        var cargo = new Arac { Plaka = "34JKL012", Marka = "Ford", Model = "Cargo", Yil = 2020, VitesTipi = VitesTipi.Manuel, SonBakimTarihi = Gun(-60), EhliyetSinifi = c };

        // --- Kursiyerler ---
        var zeynep = new Kursiyer { TcNo = "70308246202", Ad = "Zeynep", Soyad = "ARSLAN", Telefon = "05051234567", Email = "zeynep.arslan@mail.com", DogumTarihi = new DateTime(2006, 4, 12), KayitTarihi = Gun(-60), Durum = KursiyerDurumu.SinavAsamasinda, EhliyetSinifi = b };
        var can = new Kursiyer { TcNo = "91948219968", Ad = "Can", Soyad = "ÖZTÜRK", Telefon = "05069876543", DogumTarihi = new DateTime(2007, 11, 3), KayitTarihi = Gun(-45), EhliyetSinifi = b };
        var ece = new Kursiyer { TcNo = "45181909322", Ad = "Ece", Soyad = "ŞAHİN", Telefon = "05387654321", Email = "ece.sahin@mail.com", DogumTarihi = new DateTime(2004, 2, 25), KayitTarihi = Gun(-90), Durum = KursiyerDurumu.SinavAsamasinda, EhliyetSinifi = a2 };
        var burak = new Kursiyer { TcNo = "88657975476", Ad = "Burak", Soyad = "ÇELİK", Telefon = "05421239876", DogumTarihi = new DateTime(2005, 8, 30), KayitTarihi = Gun(-20), EhliyetSinifi = b };
        var selin = new Kursiyer { TcNo = "42319487592", Ad = "Selin", Soyad = "AYDIN", Telefon = "05553217654", Email = "selin.aydin@mail.com", DogumTarihi = new DateTime(1998, 12, 1), KayitTarihi = Gun(-10), EhliyetSinifi = c };

        db.AddRange(b, a2, c, ahmet, elif, murat, egea, clio, honda, cargo, zeynep, can, ece, burak, selin);

        DireksiyonDersi Ders(Kursiyer k, Egitmen e, Arac a, DateTime baslangic, DersDurumu durum,
                             int? performans = null, string? not = null) =>
            new() { Kursiyer = k, Egitmen = e, Arac = a, BaslangicZamani = baslangic, SureDakika = 50,
                    Durum = durum, Performans = performans, EgitmenNotu = not };

        // --- Direksiyon dersleri ---
        db.AddRange(
            // Zeynep (B): direksiyon saati henüz eksik olduğu için direksiyon sınavına giremez
            Ders(zeynep, ahmet, egea, Gun(-40, 10), DersDurumu.Tamamlandi, 3, "Debriyaj kontrolünde zorlanıyor, yokuş kalkışında stop etti."),
            Ders(zeynep, ahmet, egea, Gun(-36, 10), DersDurumu.Tamamlandi, 3, "Şerit takibi iyi. Ayna kontrolünü unutuyor."),
            Ders(zeynep, ahmet, egea, Gun(-32, 10), DersDurumu.Tamamlandi, 4, "Yokuş kalkışı düzeldi. Paralel parkta direksiyon yönünü karıştırıyor."),
            Ders(zeynep, ahmet, egea, Gun(-28, 10), DersDurumu.Tamamlandi, 4, "Kavşak geçişleri güvenli. Park hâlâ zayıf."),
            Ders(zeynep, elif, egea, Gun(-24, 14), DersDurumu.Tamamlandi, 3, "Paralel park 3 denemede 1 başarılı. Gergin, hızlı karar veremiyor."),
            Ders(zeynep, ahmet, egea, Gun(-7, 10), DersDurumu.Tamamlandi, 5, "Trafikte özgüveni arttı, park dışında sınava hazır."),
            Ders(zeynep, ahmet, egea, Gun(2, 10), DersDurumu.Planlandi),
            // Can (B): yeni başladı
            Ders(can, elif, clio, Gun(-21, 16), DersDurumu.Tamamlandi, 2, "Çok hızlı kullanıyor, takip mesafesine dikkat etmiyor."),
            Ders(can, elif, clio, Gun(-14, 16), DersDurumu.Gelmedi, null, "Habersiz gelmedi."),
            Ders(can, elif, clio, Gun(-5, 16), DersDurumu.Tamamlandi, 3, "Hız kontrolü biraz daha iyi. Sinyal kullanmayı unutuyor."),
            Ders(can, elif, clio, Gun(3, 16), DersDurumu.Planlandi),
            // Burak (B)
            Ders(burak, ahmet, clio, Gun(-3, 11), DersDurumu.Tamamlandi, 4, "Otomatik vitese hızlı uyum sağladı."),
            Ders(burak, ahmet, clio, Gun(4, 11), DersDurumu.Planlandi));

        // Ece (A2): eğitimi tamamlandığı için (15 ders x 50 dk = 12,5 saat) direksiyon sınavına girebilir
        string[] eceNotlari =
        {
            "Denge iyi, slalomda yavaş.", "Viteste kararsız.", "Fren mesafesini iyi ayarlıyor.",
            "Slalom ve 8 çizme başarılı.", "Trafikte güvenli, dönüşlerde ayak indiriyor."
        };
        for (int i = 0; i < 15; i++)
        {
            db.Add(Ders(ece, murat, honda, Gun(-75 + i * 2, 9), DersDurumu.Tamamlandi,
                        performans: Math.Min(5, 3 + i / 5), not: eceNotlari[i % eceNotlari.Length]));
        }

        // --- Sınavlar ---
        db.AddRange(
            new TeorikSinav { Kursiyer = zeynep, Tarih = Gun(-15), DenemeNo = 1, DogruSayisi = 42 },
            new TeorikSinav { Kursiyer = can, Tarih = Gun(-15), DenemeNo = 1, DogruSayisi = 30 },
            new TeorikSinav { Kursiyer = ece, Tarih = Gun(-60), DenemeNo = 1, DogruSayisi = 45 },
            new DireksiyonSinavi { Kursiyer = ece, Arac = honda, Tarih = Gun(-40), DenemeNo = 1, Gecti = false,
                                   HataNotlari = "Slalomda koni devirdi." });

        // --- Ödemeler (dashboard'da görünmesi için biri bu aya ait) ---
        db.AddRange(
            new Odeme { Kursiyer = zeynep, Tutar = 14000m, Tarih = Gun(-60), OdemeTipi = OdemeTipi.KrediKarti, Aciklama = "Peşinat" },
            new Odeme { Kursiyer = zeynep, Tutar = 7000m, Tarih = Gun(0), OdemeTipi = OdemeTipi.Havale, Aciklama = "2. taksit" },
            new Odeme { Kursiyer = can, Tutar = 10000m, Tarih = Gun(-45), OdemeTipi = OdemeTipi.Nakit, Aciklama = "Peşinat" },
            new Odeme { Kursiyer = ece, Tutar = 18000m, Tarih = Gun(-90), OdemeTipi = OdemeTipi.KrediKarti, Aciklama = "Tek çekim" },
            new Odeme { Kursiyer = burak, Tutar = 7000m, Tarih = Gun(-20), OdemeTipi = OdemeTipi.Nakit, Aciklama = "Peşinat" },
            new Odeme { Kursiyer = selin, Tutar = 20000m, Tarih = Gun(-10), OdemeTipi = OdemeTipi.Havale, Aciklama = "Peşinat" });

        db.SaveChanges();
    }
}
