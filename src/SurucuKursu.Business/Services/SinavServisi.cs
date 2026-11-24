using Microsoft.EntityFrameworkCore;
using SurucuKursu.Business.Common;
using SurucuKursu.DataAccess.Repositories;
using SurucuKursu.Entities.Entities;
using SurucuKursu.Entities.Enums;

namespace SurucuKursu.Business.Services;

/// <summary>
/// Teorik ve direksiyon sınavlarını tek serviste yönetir.
/// Sınav türüne özgü kurallar için çalışma anında türe bakılır (is / OfType),
/// başarı kararı ise her sınıfın kendi BasariliMi() metodundan gelir (çok biçimlilik).
/// </summary>
public class SinavServisi : ServisBase<Sinav>
{
    public const int MaksimumHak = 4;

    private readonly IRepository<Kursiyer> _kursiyerRepo;
    private readonly IRepository<Arac> _aracRepo;

    public SinavServisi(IRepository<Sinav> repo, IRepository<Kursiyer> kursiyerRepo, IRepository<Arac> aracRepo,
                        Oturum? oturum)
        : base(repo, oturum)
    {
        _kursiyerRepo = kursiyerRepo;
        _aracRepo = aracRepo;
    }

    protected override string VarlikAdi => "Sınav";
    protected override Yetki OkumaYetkisi => Yetki.SinavGoruntule;
    protected override Yetki YazmaYetkisi => Yetki.SinavGir;

    protected override List<Sinav> TumKayitlar() =>
        Repo.Sorgula()
            .Include(s => s.Kursiyer)
            .Include(s => ((DireksiyonSinavi)s).Arac)   // yalnızca direksiyon sınavlarında araç vardır
            .OrderByDescending(s => s.Tarih).ThenByDescending(s => s.Id)
            .ToList();

    /// <summary>Kursiyer hesabıyla giriş yapan kişinin kendi sınavları (yalnızca görüntüleme).</summary>
    public List<Sinav> KendiSinavlarim()
    {
        int kursiyerId = Oturum?.KursiyerId
            ?? throw new YetkisizIslemException("Bu liste yalnızca kursiyer hesapları içindir.");
        return Repo.Sorgula()
            .Include(s => ((DireksiyonSinavi)s).Arac)
            .Where(s => s.KursiyerId == kursiyerId)
            .OrderByDescending(s => s.Tarih).ThenByDescending(s => s.Id)
            .ToList();
    }

    /// <summary>
    /// Sınav girişi ekranı için kursiyerin sınav özeti: teorik geçildi mi, her türde kaç hak kullanıldı.
    /// </summary>
    public (bool TeorikGecti, int TeorikDeneme, bool DireksiyonGecti, int DireksiyonDeneme) SinavOzeti(int kursiyerId)
    {
        YetkiGerekli(OkumaYetkisi);
        List<Sinav> sinavlar = Repo.Sorgula().Where(s => s.KursiyerId == kursiyerId).ToList();
        var teorik = sinavlar.OfType<TeorikSinav>().ToList();
        var direksiyon = sinavlar.OfType<DireksiyonSinavi>().ToList();
        return (teorik.Any(s => s.BasariliMi()), teorik.Count, direksiyon.Any(s => s.BasariliMi()), direksiyon.Count);
    }

    public List<Sinav> KursiyerinSinavlari(int kursiyerId)
    {
        YetkiGerekli(OkumaYetkisi);
        return Repo.Sorgula().Where(s => s.KursiyerId == kursiyerId).OrderBy(s => s.Tarih).ToList();
    }

    /// <summary>
    /// Kursiyerin direksiyon sınavına girip giremeyeceğini kontrol eder.
    /// Arayüz, butonu aktif/pasif yapmak ve nedenini göstermek için kullanabilir.
    /// </summary>
    public (bool Uygun, string? Neden) DireksiyonSinavinaUygunMu(int kursiyerId)
    {
        YetkiGerekli(YazmaYetkisi);
        try
        {
            DireksiyonSinaviKosullari(KursiyeriYukle(kursiyerId));
            return (true, null);
        }
        catch (IsKuraliException ex)
        {
            return (false, ex.Message);
        }
    }

    protected override void EklemeOncesiKontrol(Sinav sinav)
    {
        OrtakKontrol(sinav);
        Kursiyer kursiyer = KursiyeriYukle(sinav.KursiyerId);

        if (kursiyer.Durum is KursiyerDurumu.Mezun or KursiyerDurumu.Ayrildi)
            throw new IsKuraliException($"{kursiyer.AdSoyad} aktif bir kursiyer değil.");

        // Aynı türdeki önceki sınavlar (GetType ile tür karşılaştırması)
        List<Sinav> oncekiler = kursiyer.Sinavlar.Where(s => s.GetType() == sinav.GetType()).ToList();

        if (oncekiler.Any(s => s.BasariliMi()))
            throw new IsKuraliException($"{kursiyer.AdSoyad} bu sınavı ({sinav.SinavTuru}) zaten geçmiş.");
        if (oncekiler.Count >= MaksimumHak)
            throw new IsKuraliException($"{kursiyer.AdSoyad} için {sinav.SinavTuru} hakkı ({MaksimumHak}) dolmuş.");

        sinav.DenemeNo = oncekiler.Count + 1;

        if (sinav is DireksiyonSinavi direksiyon)
        {
            DireksiyonSinaviKosullari(kursiyer);
            AracKontrolu(kursiyer, direksiyon);
        }
    }

    protected override void OrtakKontrol(Sinav sinav)
    {
        if (sinav.Tarih.Date > DateTime.Today)
            throw new IsKuraliException("Sonucu girilen sınavın tarihi bugünden ileri olamaz.");
    }

    /// <summary>Sınav sonucuna göre kursiyerin durumunu günceller.</summary>
    protected override void KayitSonrasi(Sinav sinav)
    {
        Kursiyer kursiyer = _kursiyerRepo.GetirId(sinav.KursiyerId)!;

        if (sinav is DireksiyonSinavi && sinav.BasariliMi())
            kursiyer.Durum = KursiyerDurumu.Mezun;
        else if (sinav is TeorikSinav && sinav.BasariliMi())
            kursiyer.Durum = KursiyerDurumu.SinavAsamasinda;
        else
            return;

        Kaydet();
    }

    private void DireksiyonSinaviKosullari(Kursiyer kursiyer)
    {
        if (!kursiyer.Sinavlar.OfType<TeorikSinav>().Any(t => t.BasariliMi()))
            throw new IsKuraliException("Teorik sınavı geçmeyen kursiyer direksiyon sınavına giremez.");

        int gerekliSaat = kursiyer.EhliyetSinifi!.GerekliDireksiyonSaati;
        if (kursiyer.TamamlananDireksiyonSaati < gerekliSaat)
            throw new IsKuraliException(
                $"Direksiyon eğitimi tamamlanmamış: {kursiyer.TamamlananDireksiyonSaati:0.#} / {gerekliSaat} saat.");

        if (kursiyer.KalanBorc > 0)
            throw new IsKuraliException(
                $"Kurs ücreti ödenmeden direksiyon sınavına girilemez. Kalan borç: {kursiyer.KalanBorc:N2} TL.");
    }

    private void AracKontrolu(Kursiyer kursiyer, DireksiyonSinavi sinav)
    {
        Arac arac = _aracRepo.GetirId(sinav.AracId)
            ?? throw new IsKuraliException("Lütfen sınav aracını seçin.");

        if (arac.EhliyetSinifiId != kursiyer.EhliyetSinifiId)
            throw new IsKuraliException("Sınav aracı, kursiyerin ehliyet sınıfına uygun değil.");
    }

    private Kursiyer KursiyeriYukle(int kursiyerId) =>
        _kursiyerRepo.Sorgula()
            .Include(k => k.EhliyetSinifi)
            .Include(k => k.Sinavlar)
            .Include(k => k.Dersler)
            .Include(k => k.Odemeler)
            .AsSplitQuery()
            .FirstOrDefault(k => k.Id == kursiyerId)
        ?? throw new IsKuraliException("Lütfen bir kursiyer seçin.");
}
