using Microsoft.EntityFrameworkCore;
using SurucuKursu.Business.Common;
using SurucuKursu.DataAccess.Repositories;
using SurucuKursu.Entities.Entities;

namespace SurucuKursu.Business.Services;

public class OdemeServisi : ServisBase<Odeme>
{
    private readonly IRepository<Kursiyer> _kursiyerRepo;

    public OdemeServisi(IRepository<Odeme> repo, IRepository<Kursiyer> kursiyerRepo, Oturum? oturum)
        : base(repo, oturum)
    {
        _kursiyerRepo = kursiyerRepo;
    }

    protected override string VarlikAdi => "Ödeme";
    protected override Yetki OkumaYetkisi => Yetki.OdemeGoruntule;
    protected override Yetki YazmaYetkisi => Yetki.OdemeAl;

    protected override List<Odeme> TumKayitlar() =>
        Repo.Sorgula().Include(o => o.Kursiyer).OrderByDescending(o => o.Tarih).ToList();

    public List<Odeme> KursiyerinOdemeleri(int kursiyerId)
    {
        YetkiGerekli(OkumaYetkisi);
        return Repo.Sorgula().Where(o => o.KursiyerId == kursiyerId).OrderBy(o => o.Tarih).ToList();
    }

    /// <summary>Belirli tarih aralığında alınan toplam ödeme (dashboard / rapor için).</summary>
    public decimal ToplamTahsilat(DateTime baslangic, DateTime bitis)
    {
        YetkiGerekli(Yetki.RaporGoruntule);
        return Repo.Sorgula()
            .Where(o => o.Tarih >= baslangic && o.Tarih < bitis)
            .Select(o => o.Tutar)
            .ToList()   // SQLite decimal toplamını SQL'de yapamaz; toplama C# tarafında
            .Sum();
    }

    protected override void OrtakKontrol(Odeme odeme)
    {
        if (odeme.Tarih.Date > DateTime.Today)
            throw new IsKuraliException("Ödeme tarihi bugünden ileri olamaz.");

        Kursiyer kursiyer = _kursiyerRepo.Sorgula()
            .Include(k => k.EhliyetSinifi)
            .Include(k => k.Odemeler)
            .FirstOrDefault(k => k.Id == odeme.KursiyerId)
            ?? throw new IsKuraliException("Lütfen bir kursiyer seçin.");

        // Güncellemede ödemenin kendisi hesaba katılmaz
        decimal digerOdemeler = kursiyer.Odemeler.Where(o => o.Id != odeme.Id).Sum(o => o.Tutar);
        decimal kalan = kursiyer.EhliyetSinifi!.Ucret - digerOdemeler;

        if (kalan <= 0)
            throw new IsKuraliException($"{kursiyer.AdSoyad} kurs ücretinin tamamını ödemiş.");
        if (odeme.Tutar > kalan)
            throw new IsKuraliException($"Ödeme tutarı kalan borcu aşamaz. Kalan borç: {kalan:N2} TL.");
    }
}
