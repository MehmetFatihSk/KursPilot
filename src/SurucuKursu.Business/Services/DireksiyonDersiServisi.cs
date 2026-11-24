using Microsoft.EntityFrameworkCore;
using SurucuKursu.Business.Common;
using SurucuKursu.DataAccess.Repositories;
using SurucuKursu.Entities.Entities;
using SurucuKursu.Entities.Enums;

namespace SurucuKursu.Business.Services;

public class DireksiyonDersiServisi : ServisBase<DireksiyonDersi>
{
    private readonly IRepository<Kursiyer> _kursiyerRepo;
    private readonly IRepository<Egitmen> _egitmenRepo;
    private readonly IRepository<Arac> _aracRepo;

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

    public List<DireksiyonDersi> KursiyerinDersleri(int kursiyerId)
    {
        YetkiGerekli(OkumaYetkisi);
        return DetayliSorgu().Where(d => d.KursiyerId == kursiyerId).OrderBy(d => d.BaslangicZamani).ToList();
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

    public void DersiIptalEt(int dersId)
    {
        YetkiGerekli(YazmaYetkisi);
        DireksiyonDersi ders = KayitGetir(dersId);
        if (ders.Durum != DersDurumu.Planlandi)
            throw new IsKuraliException("Yalnızca 'Planlandı' durumundaki dersler iptal edilebilir.");

        ders.Durum = DersDurumu.IptalEdildi;
        Kaydet();
    }

    protected override void OrtakKontrol(DireksiyonDersi ders)
    {
        Kursiyer kursiyer = _kursiyerRepo.GetirId(ders.KursiyerId)
            ?? throw new IsKuraliException("Lütfen bir kursiyer seçin.");
        Egitmen egitmen = _egitmenRepo.GetirId(ders.EgitmenId)
            ?? throw new IsKuraliException("Lütfen bir eğitmen seçin.");
        Arac arac = _aracRepo.GetirId(ders.AracId)
            ?? throw new IsKuraliException("Lütfen bir araç seçin.");

        // Aktiflik kuralları yalnızca ileriye dönük (planlanan) derslerde aranır;
        // geçmiş bir dersin kaydı düzeltilirken engel olmasın.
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
    /// Aynı eğitmen, araç veya kursiyerin bu dersle zamanı kesişen başka bir dersi var mı?
    /// Önce veritabanından ilgili günün dersleri çekilir, kesişim DireksiyonDersi.ZamanCakisiyor ile bulunur.
    /// </summary>
    private void CakismaKontrolu(DireksiyonDersi ders)
    {
        if (ders.Durum == DersDurumu.IptalEdildi)
            return;

        // Gece yarısını aşan dersleri de yakalamak için bir önceki günden başlanır
        DateTime aramaBaslangic = ders.BaslangicZamani.Date.AddDays(-1);
        DateTime aramaBitis = ders.BaslangicZamani.Date.AddDays(2);

        List<DireksiyonDersi> adaylar = Repo.Sorgula()
            .Where(d => d.Id != ders.Id
                        && d.Durum != DersDurumu.IptalEdildi
                        && d.BaslangicZamani >= aramaBaslangic && d.BaslangicZamani < aramaBitis
                        && (d.EgitmenId == ders.EgitmenId || d.AracId == ders.AracId || d.KursiyerId == ders.KursiyerId))
            .ToList();

        DireksiyonDersi? cakisan = adaylar.FirstOrDefault(d => d.ZamanCakisiyor(ders));
        if (cakisan is null)
            return;

        string zaman = $"{cakisan.BaslangicZamani:dd.MM.yyyy HH:mm}-{cakisan.BitisZamani:HH:mm}";
        string kim = cakisan.EgitmenId == ders.EgitmenId ? "Eğitmenin"
                   : cakisan.AracId == ders.AracId ? "Aracın"
                   : "Kursiyerin";

        throw new IsKuraliException($"{kim} bu saatte başka bir dersi var ({zaman}).");
    }

    private IQueryable<DireksiyonDersi> DetayliSorgu() =>
        Repo.Sorgula()
            .Include(d => d.Kursiyer)
            .Include(d => d.Egitmen)
            .Include(d => d.Arac);
}
