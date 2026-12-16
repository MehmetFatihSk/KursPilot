using SurucuKursu.Entities.Entities;
using SurucuKursu.Entities.Enums;

namespace SurucuKursu.Business.Planlama;

/// <summary>Otomatik ders planlamanın kuralları. Ayarlar ekranı olmadığı için şimdilik sabit varsayılanlar kullanılır.</summary>
public sealed record PlanlamaAyarlari
{
    public static PlanlamaAyarlari Varsayilan { get; } = new();

    /// <summary>Bir kursiyere haftada planlanacak ders sayısı.</summary>
    public int HaftalikDers { get; init; } = 2;

    /// <summary>Teorik sınavı geçmiş (direksiyon sınavına yaklaşan) kursiyerler için haftalık ders sayısı.</summary>
    public int SinavaYakinHaftalikDers { get; init; } = 3;

    /// <summary>Bir eğitmenin bir günde verebileceği en fazla ders.</summary>
    public int GunlukEgitmenDersi { get; init; } = 8;

    /// <summary>Çalışma günleri: pazartesiden itibaren kaç gün (6: pazartesi-cumartesi).</summary>
    public int CalismaGunu { get; init; } = 6;

    /// <summary>İlk dersin başladığı saat.</summary>
    public int IlkDersSaati { get; init; } = 9;

    /// <summary>Son dersin başladığı saat (17:00 dersi 17:50'de biter, 18:00'de kurs kapanır).</summary>
    public int SonDersSaati { get; init; } = 17;

    public int DersSuresi { get; init; } = 50;
}

/// <summary>Planlayıcının önerdiği tek bir ders (henüz kaydedilmemiştir).</summary>
public sealed record DersOnerisi(int KursiyerId, string Kursiyer, int EgitmenId, string Egitmen,
                                 int AracId, string Arac, DateTime Baslangic, int SureDakika)
{
    public DateTime Bitis => Baslangic.AddMinutes(SureDakika);
}

/// <summary>Planlamanın sonucu: önerilen dersler ve yerleştirilemeyen kursiyerler için açıklamalar.</summary>
public sealed record PlanlamaSonucu(IReadOnlyList<DersOnerisi> Oneriler, IReadOnlyList<string> Uyarilar);

/// <summary>Onaylanan önerilerin kaydı: kaç ders kaydedildi, hangileri neden atlandı.</summary>
public sealed record OneriKayitSonucu(int Kaydedilen, IReadOnlyList<string> Atlananlar);

/// <summary>
/// Bir haftanın direksiyon derslerini otomatik önerir. Veritabanına erişmez; kendisine verilen
/// kursiyer, eğitmen, araç ve mevcut ders listeleriyle çalışır (bu yüzden tek başına test edilebilir).
///
/// Yöntem:
///  1) Eğitimi bitmemiş kursiyerler öncelik sırasına dizilir: teorik sınavı geçenler önce,
///     sonra kalan saati az olanlar (sınava en yakın olan beklemesin diye).
///  2) Dersler tur tur dağıtılır: önce herkese birer ders, sonra ikinci ders... Böylece eğitmenler
///     dolmadan önce her kursiyer en az bir ders alır.
///  3) Her ders kurallara uyan saatlerden birine yerleştirilir: kursiyerin önceki eğitmeni önce denenir,
///     araç kursiyerin sınıfına uygun olmalıdır, kimse aynı saatte iki derse atanmaz,
///     kursiyere günde en fazla bir ders verilir, eğitmenin günlük ders sınırı aşılmaz.
///  4) Dersler sabaha toplanmasın diye uygun saatler arasından en sakin olanı seçilir (bkz. EnSakinSaat).
/// </summary>
public class DersPlanlayici
{
    /// <summary>Planlamada dikkate alınan dolu zaman aralığı (mevcut veya yeni önerilen ders).</summary>
    private sealed record DoluSaat(int KursiyerId, int EgitmenId, int AracId, DateTime Baslangic, DateTime Bitis)
    {
        /// <summary>İki zaman aralığı üst üste biniyorsa true döner.</summary>
        public bool Kesisiyor(DateTime baslangic, DateTime bitis) => Baslangic < bitis && baslangic < Bitis;
    }

    /// <summary>Planlanacak kursiyer ve bu hafta alması gereken ders sayısı.</summary>
    private sealed record Aday(Kursiyer Kursiyer, int DersSayisi);

    private readonly List<Egitmen> _egitmenler;
    private readonly List<Arac> _araclar;
    private readonly PlanlamaAyarlari _ayarlar;
    private readonly List<DoluSaat> _doluSaatler;

    /// <param name="egitmenler">Aktif eğitmenler.</param>
    /// <param name="araclar">Aktif araçlar.</param>
    /// <param name="mevcutDersler">Haftadaki iptal edilmemiş dersler (çakışmaları önlemek için).</param>
    public DersPlanlayici(IEnumerable<Egitmen> egitmenler, IEnumerable<Arac> araclar,
                          IEnumerable<DireksiyonDersi> mevcutDersler, PlanlamaAyarlari ayarlar)
    {
        _egitmenler = egitmenler.ToList();
        _araclar = araclar.ToList();
        _ayarlar = ayarlar;
        _doluSaatler = mevcutDersler
            .Where(d => d.Durum != DersDurumu.IptalEdildi)
            .Select(d => new DoluSaat(d.KursiyerId, d.EgitmenId, d.AracId, d.BaslangicZamani, d.BitisZamani))
            .ToList();
    }

    /// <param name="kursiyerler">Dersleri, sınavları ve ehliyet sınıfı yüklenmiş aktif kursiyerler.</param>
    /// <param name="haftaBasi">Planlanacak haftanın pazartesi günü.</param>
    /// <param name="simdi">Bu andan önceki saatlere ders önerilmez.</param>
    public PlanlamaSonucu Planla(IEnumerable<Kursiyer> kursiyerler, DateTime haftaBasi, DateTime simdi)
    {
        List<Aday> adaylar = kursiyerler
            .Select(k => new Aday(k, BuHaftakiIhtiyac(k, haftaBasi, simdi)))
            .Where(a => a.DersSayisi > 0)
            .OrderByDescending(a => TeorikGecti(a.Kursiyer))
            .ThenBy(a => KalanDakika(a.Kursiyer, simdi))
            .ThenBy(a => a.Kursiyer.Id)
            .ToList();

        List<DateTime> saatler = HaftaninSaatleri(haftaBasi, simdi).ToList();
        var oneriler = new List<DersOnerisi>();
        var uyarilar = new List<string>();
        var yerlesemeyenler = new HashSet<int>();

        int enCokDers = adaylar.Count == 0 ? 0 : adaylar.Max(a => a.DersSayisi);
        for (int tur = 1; tur <= enCokDers; tur++)
        {
            foreach (Aday aday in adaylar.Where(a => a.DersSayisi >= tur && !yerlesemeyenler.Contains(a.Kursiyer.Id)))
            {
                DersOnerisi? oneri = DersYerlestir(aday.Kursiyer, saatler, out string? neden);
                if (oneri is not null)
                {
                    oneriler.Add(oneri);
                    continue;
                }
                yerlesemeyenler.Add(aday.Kursiyer.Id);
                uyarilar.Add($"{aday.Kursiyer.AdSoyad}: {tur}. ders yerleştirilemedi ({neden}).");
            }
        }

        return new PlanlamaSonucu(oneriler.OrderBy(o => o.Baslangic).ToList(), uyarilar);
    }

    // ---------- Kursiyerin ihtiyacı ----------

    /// <summary>
    /// Kursiyerin bu hafta alması gereken ders sayısı: haftalık hedeften bu haftaki mevcut dersleri çıkarır,
    /// kalan eğitim saatini aşmayacak şekilde sınırlar.
    /// </summary>
    private int BuHaftakiIhtiyac(Kursiyer kursiyer, DateTime haftaBasi, DateTime simdi)
    {
        int kalan = KalanDakika(kursiyer, simdi);
        if (kalan <= 0)
            return 0;

        int hedef = TeorikGecti(kursiyer) ? _ayarlar.SinavaYakinHaftalikDers : _ayarlar.HaftalikDers;
        int buHafta = kursiyer.Dersler.Count(d => d.Durum != DersDurumu.IptalEdildi
                                                  && d.BaslangicZamani >= haftaBasi && d.BaslangicZamani < haftaBasi.AddDays(7));
        int gerekenDers = (int)Math.Ceiling(kalan / (double)_ayarlar.DersSuresi);
        return Math.Max(0, Math.Min(hedef - buHafta, gerekenDers));
    }

    /// <summary>Sınıfın gerektirdiği süreden tamamlanan ve ileriye planlanmış derslerin düşülmesiyle kalan süre.</summary>
    private static int KalanDakika(Kursiyer kursiyer, DateTime simdi)
    {
        int gereken = (kursiyer.EhliyetSinifi?.GerekliDireksiyonSaati ?? 0) * 60;
        int alinan = kursiyer.Dersler
            .Where(d => d.Durum == DersDurumu.Tamamlandi || (d.Durum == DersDurumu.Planlandi && d.BaslangicZamani >= simdi))
            .Sum(d => d.SureDakika);
        return gereken - alinan;
    }

    /// <summary>Kursiyer teorik sınavı geçtiyse true döner (öncelik sırası için).</summary>
    private static bool TeorikGecti(Kursiyer kursiyer) =>
        kursiyer.Sinavlar.OfType<TeorikSinav>().Any(s => s.BasariliMi());

    // ---------- Yerleştirme ----------

    /// <summary>Haftanın çalışma günlerindeki ders başlangıç saatleri; geçmiş saatler atlanır.</summary>
    private IEnumerable<DateTime> HaftaninSaatleri(DateTime haftaBasi, DateTime simdi)
    {
        for (int gun = 0; gun < _ayarlar.CalismaGunu; gun++)
            for (int saat = _ayarlar.IlkDersSaati; saat <= _ayarlar.SonDersSaati; saat++)
            {
                DateTime baslangic = haftaBasi.Date.AddDays(gun).AddHours(saat);
                if (baslangic > simdi)
                    yield return baslangic;
            }
    }

    /// <summary>Kursiyere kurallara uyan en sakin saati bulur; hiçbir saat uymazsa nedenini döner.</summary>
    private DersOnerisi? DersYerlestir(Kursiyer kursiyer, List<DateTime> saatler, out string? neden)
    {
        List<Arac> uygunAraclar = AracSirasi(kursiyer);
        if (uygunAraclar.Count == 0)
        {
            neden = $"{kursiyer.EhliyetSinifi?.Kod} sınıfına uygun aktif araç yok";
            return null;
        }

        foreach (Egitmen egitmen in EgitmenSirasi(kursiyer))
        {
            // Bu eğitmenle kurallara uyan saatler (her saat için ilk boş uygun araçla birlikte)
            var uygunSaatler = saatler
                .Where(s => KursiyerBosMu(kursiyer.Id, s) && EgitmenBosMu(egitmen.Id, s, s.AddMinutes(_ayarlar.DersSuresi)))
                .Select(s => (Baslangic: s, Arac: uygunAraclar.FirstOrDefault(a => AracBosMu(a.Id, s, s.AddMinutes(_ayarlar.DersSuresi)))))
                .Where(x => x.Arac is not null)
                .ToList();
            if (uygunSaatler.Count == 0)
                continue;

            var secilen = uygunSaatler.MinBy(x => EnSakinSaat(x.Baslangic));
            DateTime baslangic = secilen.Baslangic;
            Arac arac = secilen.Arac!;

            _doluSaatler.Add(new DoluSaat(kursiyer.Id, egitmen.Id, arac.Id, baslangic, baslangic.AddMinutes(_ayarlar.DersSuresi)));
            neden = null;
            return new DersOnerisi(kursiyer.Id, kursiyer.AdSoyad, egitmen.Id, egitmen.AdSoyad,
                                   arac.Id, $"{arac.Plaka} ({arac.Marka} {arac.Model})", baslangic, _ayarlar.DersSuresi);
        }

        neden = "bu hafta uygun eğitmen, araç veya saat kalmadı";
        return null;
    }

    /// <summary>
    /// Saatin ne kadar sakin olduğunu gösteren sıralama anahtarı (küçük olan seçilir). Öncelik sırasıyla:
    ///  1) O gün kursta daha az ders olan gün (dersler haftaya dağılır),
    ///  2) Aynı saatte başlayan daha az ders olan saat (aynı saate yığılma olmaz),
    ///  3) Saat sırası: önce iki saat arayla 09, 11, 13, 15, 17; sonra aradaki 10, 12, 14, 16 (gün içine dağılır),
    ///  4) Eşitlikte haftanın daha erken günü.
    /// </summary>
    private (int GunYuku, int AyniSaatteki, bool AraSaat, int SaatFarki, DateTime Gun) EnSakinSaat(DateTime baslangic)
    {
        int saatFarki = baslangic.Hour - _ayarlar.IlkDersSaati;
        return (_doluSaatler.Count(d => d.Baslangic.Date == baslangic.Date),
                _doluSaatler.Count(d => d.Baslangic == baslangic),
                saatFarki % 2 == 1,   // false önce gelir: 09, 11, 13... sonra 10, 12, 14...
                saatFarki,
                baslangic.Date);
    }

    /// <summary>Kursiyerin daha önce en çok ders aldığı eğitmenler önce; diğerleri bu haftaki ders yükü azdan çoğa.</summary>
    private IEnumerable<Egitmen> EgitmenSirasi(Kursiyer kursiyer)
    {
        Dictionary<int, int> oncekiDersler = kursiyer.Dersler
            .Where(d => d.Durum != DersDurumu.IptalEdildi)
            .GroupBy(d => d.EgitmenId)
            .ToDictionary(g => g.Key, g => g.Count());

        return _egitmenler
            .OrderByDescending(e => oncekiDersler.GetValueOrDefault(e.Id))
            .ThenBy(e => _doluSaatler.Count(d => d.EgitmenId == e.Id))
            .ThenBy(e => e.Id);
    }

    /// <summary>Kursiyerin sınıfına uygun araçlar; kursiyerin daha önce kullandığı araç önce.</summary>
    private List<Arac> AracSirasi(Kursiyer kursiyer)
    {
        HashSet<int> kullanilanlar = kursiyer.Dersler.Select(d => d.AracId).ToHashSet();
        return _araclar
            .Where(a => a.EhliyetSinifiId == kursiyer.EhliyetSinifiId)
            .OrderByDescending(a => kullanilanlar.Contains(a.Id))
            .ThenBy(a => a.Id)
            .ToList();
    }

    /// <summary>Kursiyerin o gün başka dersi yoksa boştur (günde en fazla bir ders).</summary>
    private bool KursiyerBosMu(int kursiyerId, DateTime baslangic) =>
        !_doluSaatler.Any(d => d.KursiyerId == kursiyerId && d.Baslangic.Date == baslangic.Date);

    /// <summary>Eğitmenin o saatte dersi yoksa ve günlük ders sınırı dolmadıysa eğitmen boştur.</summary>
    private bool EgitmenBosMu(int egitmenId, DateTime baslangic, DateTime bitis)
    {
        List<DoluSaat> egitmeninDersleri = _doluSaatler.Where(d => d.EgitmenId == egitmenId).ToList();
        return egitmeninDersleri.Count(d => d.Baslangic.Date == baslangic.Date) < _ayarlar.GunlukEgitmenDersi
               && !egitmeninDersleri.Any(d => d.Kesisiyor(baslangic, bitis));
    }

    /// <summary>Araç o saatte başka bir derste kullanılmıyorsa boştur.</summary>
    private bool AracBosMu(int aracId, DateTime baslangic, DateTime bitis) =>
        !_doluSaatler.Any(d => d.AracId == aracId && d.Kesisiyor(baslangic, bitis));
}
