using Microsoft.EntityFrameworkCore;
using SurucuKursu.Business.Common;
using SurucuKursu.DataAccess.Repositories;
using SurucuKursu.Entities.Entities;
using SurucuKursu.Entities.Enums;

namespace SurucuKursu.Business.Services;

/// <summary>Bir aya ait toplam tahsilat.</summary>
public sealed record AylikTahsilat(DateTime Ay, decimal Tutar);

/// <summary>Bir eğitmenin seçilen dönemdeki ders sayısı (iptal edilenler hariç).</summary>
public sealed record EgitmenDersYuku(string Egitmen, int DersSayisi);

/// <summary>Bir sınav türünde girilen ve geçilen sınav sayısı.</summary>
public sealed record SinavBasarisi(int Gecen, int Toplam)
{
    public double Oran => Toplam == 0 ? 0 : 100.0 * Gecen / Toplam;
}

/// <summary>Eğitmen ders yükü raporunun bir satırı: seçilen dönemdeki derslerin durumlara göre dağılımı.</summary>
public sealed record EgitmenRaporSatiri(string Egitmen, int Tamamlanan, int Planli, int Gelmedi, int Iptal,
                                        double TamamlananSaat, double? OrtalamaPuan);

/// <summary>Dashboard ekranında gösterilen tüm özet bilgiler.</summary>
public sealed record DashboardVerisi(
    int AktifKursiyer,
    int ToplamKursiyer,
    decimal BuAyTahsilat,
    decimal BekleyenAlacak,
    int BuAyDers,
    int BuAyTamamlanan,
    SinavBasarisi Teorik,
    SinavBasarisi Direksiyon,
    IReadOnlyList<AylikTahsilat> SonAylarTahsilat,
    IReadOnlyList<EgitmenDersYuku> EgitmenYukleri,
    IReadOnlyDictionary<KursiyerDurumu, int> KursiyerDurumlari);

/// <summary>
/// Yönetim ekranları için özet istatistikler ve raporlar (Dashboard, Raporlar).
/// Tek bir varlığa bağlı olmadığı için ServisBase'den türemez; yetki kontrolünü kendisi yapar.
/// </summary>
public class IstatistikServisi
{
    private const int GosterilecekAySayisi = 6;

    private readonly IRepository<Kursiyer> _kursiyerRepo;
    private readonly IRepository<Odeme> _odemeRepo;
    private readonly IRepository<DireksiyonDersi> _dersRepo;
    private readonly IRepository<Sinav> _sinavRepo;
    private readonly Oturum? _oturum;

    /// <summary>İstatistikler için gereken tablolar dışarıdan verilir.</summary>
    public IstatistikServisi(IRepository<Kursiyer> kursiyerRepo, IRepository<Odeme> odemeRepo,
                             IRepository<DireksiyonDersi> dersRepo, IRepository<Sinav> sinavRepo, Oturum? oturum)
    {
        _kursiyerRepo = kursiyerRepo;
        _odemeRepo = odemeRepo;
        _dersRepo = dersRepo;
        _sinavRepo = sinavRepo;
        _oturum = oturum;
    }

    /// <summary>Rapor görüntüleme yetkisi yoksa işlem durdurulur.</summary>
    private void RaporYetkisiGerekli() =>
        (_oturum ?? throw new YetkisizIslemException()).YetkiGerekli(Yetki.RaporGoruntule);

    /// <summary>Dashboard ekranındaki kutucuk ve grafiklerin bütün verileri tek seferde hesaplanır.</summary>
    public DashboardVerisi DashboardOzeti()
    {
        RaporYetkisiGerekli();

        var ayBasi = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        List<Kursiyer> kursiyerler = _kursiyerRepo.Sorgula()
            .Include(k => k.EhliyetSinifi).Include(k => k.Odemeler).AsSplitQuery().ToList();
        List<DireksiyonDersi> buAyDersler = _dersRepo.Sorgula().Include(d => d.Egitmen)
            .Where(d => d.BaslangicZamani >= ayBasi && d.BaslangicZamani < ayBasi.AddMonths(1)
                        && d.Durum != DersDurumu.IptalEdildi)
            .ToList();
        List<Sinav> sinavlar = _sinavRepo.Sorgula().ToList();
        List<AylikTahsilat> aylar = AylikTahsilatlar(ayBasi);

        return new DashboardVerisi(
            AktifKursiyer: kursiyerler.Count(k => k.Durum is KursiyerDurumu.Aktif or KursiyerDurumu.SinavAsamasinda),
            ToplamKursiyer: kursiyerler.Count,
            BuAyTahsilat: aylar[^1].Tutar,
            BekleyenAlacak: kursiyerler.Where(k => k.Durum != KursiyerDurumu.Ayrildi).Sum(k => Math.Max(0, k.KalanBorc)),
            BuAyDers: buAyDersler.Count,
            BuAyTamamlanan: buAyDersler.Count(d => d.Durum == DersDurumu.Tamamlandi),
            Teorik: Basari(sinavlar.OfType<TeorikSinav>()),
            Direksiyon: Basari(sinavlar.OfType<DireksiyonSinavi>()),
            SonAylarTahsilat: aylar,
            EgitmenYukleri: buAyDersler
                .GroupBy(d => d.Egitmen?.AdSoyad ?? "")
                .Select(g => new EgitmenDersYuku(g.Key, g.Count()))
                .OrderByDescending(y => y.DersSayisi)
                .ToList(),
            KursiyerDurumlari: Enum.GetValues<KursiyerDurumu>()
                .ToDictionary(durum => durum, durum => kursiyerler.Count(k => k.Durum == durum)));
    }

    // ---------- Raporlar (tarih aralıkları gün olarak, iki uç dahil) ----------

    /// <summary>Tarih aralığında alınan ödemeler, kursiyerleriyle birlikte, eskiden yeniye.</summary>
    public List<Odeme> OdemeDokumu(DateTime baslangic, DateTime bitis)
    {
        RaporYetkisiGerekli();
        return _odemeRepo.Sorgula().Include(o => o.Kursiyer)
            .Where(o => o.Tarih >= baslangic.Date && o.Tarih < bitis.Date.AddDays(1))
            .OrderBy(o => o.Tarih).ThenBy(o => o.Id)
            .ToList();
    }

    /// <summary>Tarih aralığındaki derslerin eğitmenlere göre dağılımı, en çok dersi tamamlayan üstte.</summary>
    public List<EgitmenRaporSatiri> EgitmenDersYukleri(DateTime baslangic, DateTime bitis)
    {
        RaporYetkisiGerekli();
        List<DireksiyonDersi> dersler = _dersRepo.Sorgula().Include(d => d.Egitmen)
            .Where(d => d.BaslangicZamani >= baslangic.Date && d.BaslangicZamani < bitis.Date.AddDays(1))
            .ToList();

        return dersler
            .GroupBy(d => d.Egitmen?.AdSoyad ?? "")
            .Select(g => EgitmenSatiri(g.Key, g.ToList()))
            .OrderByDescending(s => s.Tamamlanan).ThenBy(s => s.Egitmen)
            .ToList();
    }

    /// <summary>Bir eğitmenin derslerinden durumlara göre sayılar, toplam saat ve ortalama puan hesaplanır.</summary>
    private static EgitmenRaporSatiri EgitmenSatiri(string egitmen, List<DireksiyonDersi> dersler)
    {
        List<DireksiyonDersi> tamamlanan = dersler.Where(d => d.Durum == DersDurumu.Tamamlandi).ToList();
        List<int> puanlar = tamamlanan.Where(d => d.Performans is not null).Select(d => d.Performans!.Value).ToList();

        return new EgitmenRaporSatiri(
            egitmen,
            Tamamlanan: tamamlanan.Count,
            Planli: dersler.Count(d => d.Durum == DersDurumu.Planlandi),
            Gelmedi: dersler.Count(d => d.Durum == DersDurumu.Gelmedi),
            Iptal: dersler.Count(d => d.Durum == DersDurumu.IptalEdildi),
            TamamlananSaat: tamamlanan.Sum(d => d.SureDakika) / 60.0,
            OrtalamaPuan: puanlar.Count == 0 ? null : puanlar.Average());
    }

    /// <summary>Kursa devam eden kursiyerlerin (ayrılanlar hariç) ücret, ödenen ve kalan borç bilgileri.</summary>
    public List<Kursiyer> BorcDurumu()
    {
        RaporYetkisiGerekli();
        return _kursiyerRepo.Sorgula()
            .Include(k => k.EhliyetSinifi).Include(k => k.Odemeler).AsSplitQuery()
            .Where(k => k.Durum != KursiyerDurumu.Ayrildi)
            .OrderBy(k => k.Ad).ThenBy(k => k.Soyad)
            .ToList();
    }

    /// <summary>Bu ay dahil son altı ayın tahsilatları, eskiden yeniye.</summary>
    private List<AylikTahsilat> AylikTahsilatlar(DateTime buAyBasi)
    {
        DateTime ilkAy = buAyBasi.AddMonths(1 - GosterilecekAySayisi);
        // SQLite decimal toplamını SQL'de yapamaz; tutarlar okunup gruplama C# tarafında yapılır
        var odemeler = _odemeRepo.Sorgula().Where(o => o.Tarih >= ilkAy).Select(o => new { o.Tarih, o.Tutar }).ToList();

        return Enumerable.Range(0, GosterilecekAySayisi)
            .Select(i => ilkAy.AddMonths(i))
            .Select(ay => new AylikTahsilat(ay, odemeler.Where(o => o.Tarih >= ay && o.Tarih < ay.AddMonths(1)).Sum(o => o.Tutar)))
            .ToList();
    }

    /// <summary>Sınavlardan kaçının başarılı olduğu sayılır.</summary>
    private static SinavBasarisi Basari(IEnumerable<Sinav> sinavlar)
    {
        List<Sinav> liste = sinavlar.ToList();
        return new SinavBasarisi(liste.Count(s => s.BasariliMi()), liste.Count);
    }
}
