using Microsoft.EntityFrameworkCore;
using SurucuKursu.Business.Common;
using SurucuKursu.Business.Planlama;
using SurucuKursu.DataAccess.Repositories;
using SurucuKursu.Entities.Entities;
using SurucuKursu.Entities.Enums;

namespace SurucuKursu.Business.Services;

/// <summary>Direksiyon derslerinin iş kuralları: planlama, çakışma kontrolü, tamamlama, iptal, taşıma ve otomatik planlama.</summary>
public class DireksiyonDersiServisi : ServisBase<DireksiyonDersi>
{
    private readonly IRepository<Kursiyer> _kursiyerRepo;
    private readonly IRepository<Egitmen> _egitmenRepo;
    private readonly IRepository<Arac> _aracRepo;

    /// <summary>Ders kuralları için gereken tablolar (kursiyer, eğitmen, araç) dışarıdan verilir.</summary>
    public DireksiyonDersiServisi(IRepository<DireksiyonDersi> repo, IRepository<Kursiyer> kursiyerRepo,
                                  IRepository<Egitmen> egitmenRepo, IRepository<Arac> aracRepo, Oturum? oturum)
        : base(repo, oturum)
    {
        _kursiyerRepo = kursiyerRepo;
        _egitmenRepo = egitmenRepo;
        _aracRepo = aracRepo;
    }

    protected override string VarlikAdi => "Direksiyon dersi";
    protected override Yetki OkumaYetkisi => Yetki.DersGoruntule;
    protected override Yetki YazmaYetkisi => Yetki.DersPlanla;

    /// <summary>Dersler kursiyer, eğitmen ve araç bilgileriyle birlikte, en yenisi üstte listelenir.</summary>
    protected override List<DireksiyonDersi> TumKayitlar() =>
        DetayliSorgu().OrderByDescending(d => d.BaslangicZamani).ToList();

    /// <summary>Takvim ekranı için belirli bir tarih aralığındaki dersler.</summary>
    public List<DireksiyonDersi> TarihAraligindakiler(DateTime baslangic, DateTime bitis)
    {
        YetkiGerekli(OkumaYetkisi);
        return DetayliSorgu()
            .Where(d => d.BaslangicZamani >= baslangic && d.BaslangicZamani < bitis)
            .OrderBy(d => d.BaslangicZamani)
            .ToList();
    }

    /// <summary>
    /// Eğitmen hesabı: verdiği dersler. Kursiyer hesabı: aldığı dersler.
    /// (Bu roller tüm dersleri göremez, yalnızca kendilerininkini.)
    /// </summary>
    public List<DireksiyonDersi> KendiDerslerim()
    {
        IQueryable<DireksiyonDersi> sorgu = Oturum switch
        {
            { EgitmenId: int egitmenId } => DetayliSorgu().Where(d => d.EgitmenId == egitmenId),
            { KursiyerId: int kursiyerId } => DetayliSorgu().Where(d => d.KursiyerId == kursiyerId),
            _ => throw new YetkisizIslemException("Bu liste yalnızca eğitmen ve kursiyer hesapları içindir.")
        };

        return sorgu.OrderBy(d => d.BaslangicZamani).ToList();
    }

    /// <summary>Planlanmış bir dersi tamamlandı olarak işaretler ve eğitmen değerlendirmesini kaydeder.</summary>
    public void DersiTamamla(int dersId, int performans, string? egitmenNotu)
    {
        YetkiGerekli(Yetki.DersDegerlendir);
        DireksiyonDersi ders = KayitGetir(dersId);

        // Eğitmen yalnızca kendi verdiği dersi değerlendirebilir
        if (Oturum!.Rol == KullaniciRolu.Egitmen && ders.EgitmenId != Oturum.EgitmenId)
            throw new YetkisizIslemException("Yalnızca kendi verdiğiniz dersleri değerlendirebilirsiniz.");

        if (ders.Durum != DersDurumu.Planlandi)
            throw new IsKuraliException("Yalnızca 'Planlandı' durumundaki dersler tamamlanabilir.");
        if (ders.BaslangicZamani > DateTime.Now)
            throw new IsKuraliException("Henüz başlamamış bir ders tamamlandı olarak işaretlenemez.");

        ders.Durum = DersDurumu.Tamamlandi;
        ders.Performans = performans;
        ders.EgitmenNotu = egitmenNotu;
        Kaydet();
    }

    /// <summary>
    /// Kursiyer derse gelmedi. Eğitmen yalnızca kendi dersini, yönetici/sekreter tüm dersleri işaretleyebilir.
    /// Ders başlamadan işaretlenemez.
    /// </summary>
    public void GelmediOlarakIsaretle(int dersId)
    {
        DireksiyonDersi ders = KayitGetir(dersId);
        if (Oturum?.Rol == KullaniciRolu.Egitmen)
        {
            YetkiGerekli(Yetki.DersDegerlendir);
            if (ders.EgitmenId != Oturum.EgitmenId)
                throw new YetkisizIslemException("Yalnızca kendi verdiğiniz dersleri işaretleyebilirsiniz.");
        }
        else
        {
            YetkiGerekli(YazmaYetkisi);
        }

        if (ders.Durum != DersDurumu.Planlandi)
            throw new IsKuraliException("Yalnızca 'Planlandı' durumundaki dersler işaretlenebilir.");
        if (ders.BaslangicZamani > DateTime.Now)
            throw new IsKuraliException("Henüz başlamamış bir ders için 'Gelmedi' işaretlenemez.");

        ders.Durum = DersDurumu.Gelmedi;
        Kaydet();
    }

    /// <summary>Yalnızca planlanmış bir ders iptal edilebilir; iptal edilen ders çakışma hesabına katılmaz.</summary>
    public void DersiIptalEt(int dersId)
    {
        YetkiGerekli(YazmaYetkisi);
        DireksiyonDersi ders = KayitGetir(dersId);
        if (ders.Durum != DersDurumu.Planlandi)
            throw new IsKuraliException("Yalnızca 'Planlandı' durumundaki dersler iptal edilebilir.");

        ders.Durum = DersDurumu.IptalEdildi;
        Kaydet();
    }

    // ---------- Takvimde taşıma ----------

    /// <summary>
    /// Planlanmış bir dersi başka bir gün ve saate taşır (takvimde sürükle-bırak). Taşınan ders, elle girilen
    /// derslerle aynı kurallardan geçer. Aracın yeni saatte başka dersi varsa aynı sınıftan boş bir araç seçilir;
    /// eğitmen ise değiştirilmez (eğitmen doluysa taşıma reddedilir).
    /// </summary>
    /// <returns>Araç değiştiyse bunu anlatan bilgi metni; değişmediyse null.</returns>
    public string? DersiTasi(int dersId, DateTime yeniBaslangic)
    {
        YetkiGerekli(YazmaYetkisi);
        DireksiyonDersi ders = KayitGetir(dersId);
        if (ders.Durum != DersDurumu.Planlandi)
            throw new IsKuraliException("Yalnızca 'Planlandı' durumundaki dersler taşınabilir.");
        if (yeniBaslangic <= DateTime.Now)
            throw new IsKuraliException("Ders geçmiş bir saate taşınamaz.");

        DateTime eskiBaslangic = ders.BaslangicZamani;
        int eskiArac = ders.AracId;
        DateTime? eskiHatirlatma = ders.HatirlatilanZaman;
        try
        {
            ders.BaslangicZamani = yeniBaslangic;
            // Eğitmen ve kursiyer değiştirilmediği için önce onların çakışması kontrol edilir;
            // böylece reddetme nedeni doğru bildirilir (araç sorunu ancak bunlar boşsa söz konusu olur)
            CakismaKontrolu(ders, aracDahil: false);

            string? bilgi = null;
            if (!AracBosMu(ders.AracId, ders))
            {
                Arac bosArac = BosAracBul(ders)
                    ?? throw new IsKuraliException("Aracın bu saatte başka bir dersi var ve aynı sınıfta boş araç yok.");
                ders.AracId = bosArac.Id;
                bilgi = $"Dersin aracı o saatte dolu olduğu için {bosArac.Plaka} plakalı araç seçildi.";
            }
            Guncelle(ders);   // çakışma ve diğer tüm kurallar burada kontrol edilir
            return bilgi;
        }
        catch
        {
            // Taşıma olmadıysa ders, bağlamda da eski hâline döner
            ders.BaslangicZamani = eskiBaslangic;
            ders.AracId = eskiArac;
            ders.HatirlatilanZaman = eskiHatirlatma;
            throw;
        }
    }

    /// <summary>
    /// Araç, dersin saatinde başka bir derste kullanılmıyorsa boştur. Çakışma kontrolündeki gibi
    /// önce o günün çevresindeki dersler çekilir, kesişim DireksiyonDersi.ZamanCakisiyor ile bulunur.
    /// </summary>
    private bool AracBosMu(int aracId, DireksiyonDersi ders)
    {
        DateTime aramaBaslangic = ders.BaslangicZamani.Date.AddDays(-1);
        DateTime aramaBitis = ders.BaslangicZamani.Date.AddDays(2);
        return !Repo.Sorgula()
            .Where(d => d.Id != ders.Id && d.AracId == aracId
                        && d.BaslangicZamani >= aramaBaslangic && d.BaslangicZamani < aramaBitis)
            .ToList()
            .Any(d => d.ZamanCakisiyor(ders));
    }

    /// <summary>Kursiyerin sınıfına uygun, aktif ve dersin saatinde boş olan ilk araç.</summary>
    private Arac? BosAracBul(DireksiyonDersi ders)
    {
        int sinifId = _kursiyerRepo.GetirId(ders.KursiyerId)?.EhliyetSinifiId ?? 0;
        return _aracRepo.Sorgula()
            .Where(a => a.Aktif && a.EhliyetSinifiId == sinifId && a.Id != ders.AracId)
            .OrderBy(a => a.Id)
            .ToList()
            .FirstOrDefault(a => AracBosMu(a.Id, ders));
    }

    // ---------- Otomatik planlama ----------

    /// <summary>
    /// Verilen günün bulunduğu haftanın (pazartesi-pazar) derslerini otomatik önerir.
    /// Hiçbir şey kaydetmez; kayıt OnerileriKaydet ile yapılır.
    /// </summary>
    public PlanlamaSonucu HaftayiPlanla(DateTime haftaninBirGunu)
    {
        YetkiGerekli(YazmaYetkisi);
        int pazartesidenUzaklik = ((int)haftaninBirGunu.DayOfWeek + 6) % 7;   // pazartesi 0, pazar 6
        DateTime bas = haftaninBirGunu.Date.AddDays(-pazartesidenUzaklik), son = bas.AddDays(7);

        List<Kursiyer> kursiyerler = _kursiyerRepo.Sorgula()
            .Include(k => k.EhliyetSinifi).Include(k => k.Dersler).Include(k => k.Sinavlar).AsSplitQuery()
            .Where(k => k.Durum == KursiyerDurumu.Aktif || k.Durum == KursiyerDurumu.SinavAsamasinda)
            .ToList();
        // Önceki günden başlayan dersler de alınır; gece yarısını aşan ders olursa çakışma kaçmaz
        List<DireksiyonDersi> haftaninDersleri = Repo.Sorgula()
            .Where(d => d.Durum != DersDurumu.IptalEdildi && d.BaslangicZamani >= bas.AddDays(-1) && d.BaslangicZamani < son)
            .ToList();

        var planlayici = new DersPlanlayici(
            _egitmenRepo.Sorgula().Where(e => e.Aktif).ToList(),
            _aracRepo.Sorgula().Where(a => a.Aktif).ToList(),
            haftaninDersleri,
            PlanlamaAyarlari.Varsayilan);
        return planlayici.Planla(kursiyerler, bas, DateTime.Now);
    }

    /// <summary>
    /// Onaylanan önerileri ders olarak kaydeder. Her ders normal ders gibi tüm kurallardan geçer;
    /// öneriden sonra aynı saate elle ders girildiyse o öneri atlanır ve nedeni bildirilir.
    /// </summary>
    public OneriKayitSonucu OnerileriKaydet(IEnumerable<DersOnerisi> oneriler)
    {
        YetkiGerekli(YazmaYetkisi);
        int kaydedilen = 0;
        var atlananlar = new List<string>();

        foreach (DersOnerisi oneri in oneriler)
        {
            try
            {
                Ekle(new DireksiyonDersi
                {
                    KursiyerId = oneri.KursiyerId,
                    EgitmenId = oneri.EgitmenId,
                    AracId = oneri.AracId,
                    BaslangicZamani = oneri.Baslangic,
                    SureDakika = oneri.SureDakika
                });
                kaydedilen++;
            }
            catch (IsKuraliException ex)
            {
                atlananlar.Add($"{oneri.Kursiyer}, {oneri.Baslangic:dd.MM HH:mm}: {ex.Message}");
            }
        }
        return new OneriKayitSonucu(kaydedilen, atlananlar);
    }

    /// <summary>
    /// Güncellemede dersin saati, süresi, eğitmeni veya aracı değiştiyse hatırlatma işareti kaldırılır;
    /// böylece kursiyere yeni bilgilerle tekrar hatırlatma e-postası gider (DersHatirlatmaServisi).
    /// </summary>
    protected override void GuncellemeOncesiKontrol(DireksiyonDersi ders)
    {
        OrtakKontrol(ders);
        if (ders.HatirlatilanZaman is null)
            return;

        var kayitli = Repo.Sorgula().AsNoTracking()
            .Where(d => d.Id == ders.Id)
            .Select(d => new { d.BaslangicZamani, d.SureDakika, d.EgitmenId, d.AracId })
            .First();
        if (kayitli.BaslangicZamani != ders.BaslangicZamani || kayitli.SureDakika != ders.SureDakika
            || kayitli.EgitmenId != ders.EgitmenId || kayitli.AracId != ders.AracId)
            ders.HatirlatilanZaman = null;
    }

    /// <summary>Ders kuralları: kursiyer, eğitmen ve araç aktif olmalı, araç sınıfa uygun olmalı, çakışma olmamalı.</summary>
    protected override void OrtakKontrol(DireksiyonDersi ders)
    {
        Kursiyer kursiyer = _kursiyerRepo.GetirId(ders.KursiyerId)
            ?? throw new IsKuraliException("Lütfen bir kursiyer seçin.");
        Egitmen egitmen = _egitmenRepo.GetirId(ders.EgitmenId)
            ?? throw new IsKuraliException("Lütfen bir eğitmen seçin.");
        Arac arac = _aracRepo.GetirId(ders.AracId)
            ?? throw new IsKuraliException("Lütfen bir araç seçin.");

        // Aktiflik kuralları yalnızca planlanan derslerde aranır; böylece geçmiş bir dersin
        // kaydı, kursiyer veya eğitmen sonradan pasif olsa da düzeltilebilir.
        if (ders.Durum == DersDurumu.Planlandi)
        {
            if (kursiyer.Durum is KursiyerDurumu.Mezun or KursiyerDurumu.Ayrildi)
                throw new IsKuraliException($"{kursiyer.AdSoyad} aktif bir kursiyer değil, ders planlanamaz.");
            if (!egitmen.Aktif)
                throw new IsKuraliException($"{egitmen.AdSoyad} pasif durumda, ders verilemez.");
            if (!arac.Aktif)
                throw new IsKuraliException($"{arac.Plaka} plakalı araç kullanımda değil.");
        }

        if (arac.EhliyetSinifiId != kursiyer.EhliyetSinifiId)
            throw new IsKuraliException("Seçilen araç, kursiyerin ehliyet sınıfına uygun değil.");

        if (ders.Durum == DersDurumu.Tamamlandi && ders.BaslangicZamani > DateTime.Now)
            throw new IsKuraliException("Gelecekteki bir ders 'Tamamlandı' olamaz.");
        if (ders.Durum != DersDurumu.Tamamlandi && ders.Performans is not null)
            throw new IsKuraliException("Performans puanı yalnızca tamamlanan derslere verilebilir.");

        CakismaKontrolu(ders);
    }

    /// <summary>
    /// Ders formunun kaydetmeden önce gösterdiği uyarılar: eğitmenin, aracın veya kursiyerin bu dersin
    /// saatiyle kesişen başka bir dersi varsa her biri ayrı satır olarak döner. Çakışma yoksa liste boştur.
    /// </summary>
    public List<string> CakismalariBul(DireksiyonDersi ders)
    {
        YetkiGerekli(YazmaYetkisi);
        return CakismaMesajlari(ders, aracDahil: true);
    }

    /// <summary>Çakışma varsa tüm çakışmaları tek mesajda listeleyerek kaydı reddeder.</summary>
    /// <param name="aracDahil">false verilirse yalnızca eğitmen ve kursiyer çakışmasına bakılır (ders taşırken araç sonra seçilir).</param>
    private void CakismaKontrolu(DireksiyonDersi ders, bool aracDahil = true)
    {
        List<string> mesajlar = CakismaMesajlari(ders, aracDahil);
        if (mesajlar.Count > 0)
            throw new IsKuraliException("Bu saatte çakışma var:\n" + string.Join("\n", mesajlar));
    }

    /// <summary>
    /// Aynı eğitmen, araç veya kursiyerin bu dersle zamanı kesişen dersleri bulunur ve her çakışma için
    /// kimin, hangi saatte dolu olduğunu anlatan bir satır yazılır. Önce veritabanından ilgili günün
    /// dersleri çekilir, kesişim DireksiyonDersi.ZamanCakisiyor ile bulunur.
    /// </summary>
    private List<string> CakismaMesajlari(DireksiyonDersi ders, bool aracDahil)
    {
        if (ders.Durum == DersDurumu.IptalEdildi)
            return new List<string>();

        // Gece yarısını aşan dersleri de yakalamak için bir önceki günden başlanır
        DateTime aramaBaslangic = ders.BaslangicZamani.Date.AddDays(-1);
        DateTime aramaBitis = ders.BaslangicZamani.Date.AddDays(2);

        List<DireksiyonDersi> cakisanlar = DetayliSorgu()
            .Where(d => d.Id != ders.Id
                        && d.Durum != DersDurumu.IptalEdildi
                        && d.BaslangicZamani >= aramaBaslangic && d.BaslangicZamani < aramaBitis
                        && (d.EgitmenId == ders.EgitmenId || (aracDahil && d.AracId == ders.AracId) || d.KursiyerId == ders.KursiyerId))
            .AsEnumerable()
            .Where(d => d.ZamanCakisiyor(ders))
            .OrderBy(d => d.BaslangicZamani)
            .ToList();

        var mesajlar = new List<string>();
        foreach (DireksiyonDersi d in cakisanlar)
        {
            string zaman = $"{d.BaslangicZamani:dd.MM.yyyy HH:mm}-{d.BitisZamani:HH:mm}";
            if (d.EgitmenId == ders.EgitmenId)
                mesajlar.Add($"- Eğitmen {d.Egitmen?.AdSoyad} bu saatte başka bir derste ({zaman}, kursiyer {d.Kursiyer?.AdSoyad}).");
            if (aracDahil && d.AracId == ders.AracId)
                mesajlar.Add($"- {d.Arac?.Plaka} plakalı araç bu saatte başka bir derste kullanılıyor ({zaman}).");
            if (d.KursiyerId == ders.KursiyerId)
                mesajlar.Add($"- Kursiyer {d.Kursiyer?.AdSoyad} bu saatte başka bir derste ({zaman}, eğitmen {d.Egitmen?.AdSoyad}).");
        }
        return mesajlar;
    }

    /// <summary>Ders sorgusu kursiyer, eğitmen ve araç bilgileri de yüklenecek şekilde hazırlanır.</summary>
    private IQueryable<DireksiyonDersi> DetayliSorgu() =>
        Repo.Sorgula()
            .Include(d => d.Kursiyer)
            .Include(d => d.Egitmen)
            .Include(d => d.Arac);
}
