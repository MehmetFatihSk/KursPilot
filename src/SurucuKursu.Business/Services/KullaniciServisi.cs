using Microsoft.EntityFrameworkCore;
using SurucuKursu.Business.Common;
using SurucuKursu.Business.Security;
using SurucuKursu.DataAccess.Repositories;
using SurucuKursu.Entities.Entities;
using SurucuKursu.Entities.Enums;

namespace SurucuKursu.Business.Services;

/// <summary>
/// Giriş, hesap oluşturma ve şifre işlemleri.
/// Hesap türleri: Yönetici / Sekreter (personel), Eğitmen (bir Egitmen kaydına bağlı),
/// Kursiyer (bir Kursiyer kaydına bağlı, kullanıcı adı T.C. Kimlik No'dur).
/// </summary>
public class KullaniciServisi : ServisBase<Kullanici>
{
    public const int MinimumSifreUzunlugu = 6;

    private readonly IRepository<Egitmen> _egitmenRepo;
    private readonly IRepository<Kursiyer> _kursiyerRepo;

    public KullaniciServisi(IRepository<Kullanici> repo, IRepository<Egitmen> egitmenRepo,
                            IRepository<Kursiyer> kursiyerRepo, Oturum? oturum)
        : base(repo, oturum)
    {
        _egitmenRepo = egitmenRepo;
        _kursiyerRepo = kursiyerRepo;
    }

    protected override string VarlikAdi => "Kullanıcı";
    protected override Yetki OkumaYetkisi => Yetki.KullaniciYonet;
    protected override Yetki YazmaYetkisi => Yetki.KullaniciYonet;

    protected override List<Kullanici> TumKayitlar() =>
        Repo.Sorgula()
            .Include(k => k.Egitmen)
            .Include(k => k.Kursiyer)
            .OrderBy(k => k.Rol).ThenBy(k => k.KullaniciAdi)
            .ToList();

    // ---------- Giriş ----------

    /// <summary>
    /// İlk açılışta hiç kullanıcı yoksa arayüz "ilk yöneticiyi oluştur" ekranı gösterir
    /// (varsayılan şifreyi koda gömmemek için).
    /// </summary>
    public bool HicKullaniciYokMu() => !Repo.VarMi(_ => true);

    /// <summary>Bilgiler doğruysa oturumu başlatır. Kursiyerler kullanıcı adı olarak T.C. Kimlik No girer.</summary>
    public Oturum GirisYap(string kullaniciAdi, string sifre)
    {
        string ad = (kullaniciAdi ?? "").Trim().ToLowerInvariant();
        Kullanici? kullanici = Repo.Sorgula()
            .Include(k => k.Egitmen)
            .Include(k => k.Kursiyer)
            .FirstOrDefault(k => k.KullaniciAdi == ad);

        // Kullanıcı adı mı şifre mi yanlış, bilgisini vermiyoruz (güvenlik)
        if (kullanici is null || !SifreHasher.Dogrula(sifre ?? "", kullanici.SifreHash))
            throw new IsKuraliException("Kullanıcı adı veya şifre hatalı.");
        if (!kullanici.Aktif)
            throw new IsKuraliException("Bu kullanıcı hesabı pasif durumda.");
        if (kullanici.Egitmen is { Aktif: false })
            throw new IsKuraliException("Eğitmen kaydınız pasif durumda. Yönetici ile görüşün.");
        if (kullanici.Kursiyer is { Durum: KursiyerDurumu.Ayrildi })
            throw new IsKuraliException("Kursiyer kaydınız kapatılmış. Kurs ile iletişime geçin.");

        return new Oturum(kullanici);
    }

    // ---------- Hesap oluşturma ----------

    /// <summary>Sistemde hiç kullanıcı yokken ilk yöneticiyi oluşturur (oturum gerektirmez).</summary>
    public Kullanici IlkYoneticiyiOlustur(string kullaniciAdi, string sifre)
    {
        if (!HicKullaniciYokMu())
            throw new YetkisizIslemException("Sistemde zaten kullanıcı var. Yeni hesapları yönetici oluşturur.");

        return Olustur(kullaniciAdi, sifre, KullaniciRolu.Yonetici, egitmenId: null, kursiyerId: null);
    }

    /// <summary>Yönetici veya sekreter hesabı.</summary>
    public Kullanici PersonelHesabiOlustur(string kullaniciAdi, string sifre, KullaniciRolu rol)
    {
        YetkiGerekli(YazmaYetkisi);
        if (rol is not (KullaniciRolu.Yonetici or KullaniciRolu.Sekreter))
            throw new IsKuraliException("Eğitmen ve kursiyer hesapları kendi kayıtları üzerinden oluşturulur.");

        return Olustur(kullaniciAdi, sifre, rol, egitmenId: null, kursiyerId: null);
    }

    public Kullanici EgitmenHesabiOlustur(int egitmenId, string kullaniciAdi, string sifre)
    {
        YetkiGerekli(YazmaYetkisi);
        return Olustur(kullaniciAdi, sifre, KullaniciRolu.Egitmen, egitmenId, kursiyerId: null);
    }

    /// <summary>Kursiyer hesabı; kullanıcı adı otomatik olarak kursiyerin T.C. Kimlik No'su olur.</summary>
    public Kullanici KursiyerHesabiOlustur(int kursiyerId, string sifre)
    {
        YetkiGerekli(YazmaYetkisi);
        Kursiyer kursiyer = _kursiyerRepo.GetirId(kursiyerId)
            ?? throw new IsKuraliException("Kursiyer bulunamadı.");

        return Olustur(kursiyer.TcNo, sifre, KullaniciRolu.Kursiyer, egitmenId: null, kursiyerId);
    }

    // ---------- Şifre ve durum ----------

    /// <summary>Giriş yapmış kullanıcının kendi şifresini değiştirmesi.</summary>
    public void SifremiDegistir(string eskiSifre, string yeniSifre)
    {
        if (Oturum is null)
            throw new YetkisizIslemException("Bu işlem için giriş yapmalısınız.");

        Kullanici kullanici = KayitGetir(Oturum.KullaniciId);
        if (!SifreHasher.Dogrula(eskiSifre ?? "", kullanici.SifreHash))
            throw new IsKuraliException("Mevcut şifre hatalı.");
        SifreKurallari(yeniSifre);

        kullanici.SifreHash = SifreHasher.Hashle(yeniSifre);
        Kaydet();
    }

    /// <summary>Yöneticinin, şifresini unutan bir kullanıcıya yeni şifre vermesi.</summary>
    public void SifreSifirla(int kullaniciId, string yeniSifre)
    {
        YetkiGerekli(YazmaYetkisi);
        Kullanici kullanici = KayitGetir(kullaniciId);
        SifreKurallari(yeniSifre);

        kullanici.SifreHash = SifreHasher.Hashle(yeniSifre);
        Kaydet();
    }

    public void AktiflikDegistir(int kullaniciId, bool aktif)
    {
        YetkiGerekli(YazmaYetkisi);
        Kullanici kullanici = KayitGetir(kullaniciId);

        if (!aktif)
        {
            if (kullanici.Id == Oturum!.KullaniciId)
                throw new IsKuraliException("Kendi hesabınızı pasif yapamazsınız.");
            SonYoneticiKontrolu(kullanici);
        }

        kullanici.Aktif = aktif;
        Kaydet();
    }

    // ---------- Kurallar ----------

    protected override void OrtakKontrol(Kullanici kullanici)
    {
        if (Repo.VarMi(k => k.KullaniciAdi == kullanici.KullaniciAdi && k.Id != kullanici.Id))
            throw new IsKuraliException($"'{kullanici.KullaniciAdi}' kullanıcı adı alınmış.");

        // Rol ile bağlı kayıt tutarlı olmalı
        switch (kullanici.Rol)
        {
            case KullaniciRolu.Egitmen:
                if (kullanici.EgitmenId is not int egitmenId || !_egitmenRepo.VarMi(e => e.Id == egitmenId))
                    throw new IsKuraliException("Eğitmen hesabı bir eğitmen kaydına bağlanmalıdır.");
                if (Repo.VarMi(k => k.EgitmenId == egitmenId && k.Id != kullanici.Id))
                    throw new IsKuraliException("Bu eğitmenin zaten bir kullanıcı hesabı var.");
                break;

            case KullaniciRolu.Kursiyer:
                if (kullanici.KursiyerId is not int kursiyerId || !_kursiyerRepo.VarMi(k => k.Id == kursiyerId))
                    throw new IsKuraliException("Kursiyer hesabı bir kursiyer kaydına bağlanmalıdır.");
                if (Repo.VarMi(k => k.KursiyerId == kursiyerId && k.Id != kullanici.Id))
                    throw new IsKuraliException("Bu kursiyerin zaten bir kullanıcı hesabı var.");
                break;

            default:
                if (kullanici.EgitmenId is not null || kullanici.KursiyerId is not null)
                    throw new IsKuraliException("Personel hesapları eğitmen veya kursiyer kaydına bağlanamaz.");
                break;
        }
    }

    protected override void SilmeOncesiKontrol(Kullanici kullanici)
    {
        if (kullanici.Id == Oturum!.KullaniciId)
            throw new IsKuraliException("Kendi hesabınızı silemezsiniz.");
        SonYoneticiKontrolu(kullanici);
    }

    private void SonYoneticiKontrolu(Kullanici kullanici)
    {
        bool sonYonetici = kullanici.Rol == KullaniciRolu.Yonetici &&
                           !Repo.VarMi(k => k.Rol == KullaniciRolu.Yonetici && k.Aktif && k.Id != kullanici.Id);
        if (sonYonetici)
            throw new IsKuraliException("Sistemdeki son aktif yönetici silinemez veya pasif yapılamaz.");
    }

    private Kullanici Olustur(string kullaniciAdi, string sifre, KullaniciRolu rol, int? egitmenId, int? kursiyerId)
    {
        SifreKurallari(sifre);

        var kullanici = new Kullanici
        {
            KullaniciAdi = kullaniciAdi,
            SifreHash = SifreHasher.Hashle(sifre),
            Rol = rol,
            EgitmenId = egitmenId,
            KursiyerId = kursiyerId
        };

        EkleIslemi(kullanici);   // yetki, çağıran metotta kontrol edildi
        return kullanici;
    }

    private static void SifreKurallari(string sifre)
    {
        if (string.IsNullOrEmpty(sifre) || sifre.Length < MinimumSifreUzunlugu)
            throw new IsKuraliException($"Şifre en az {MinimumSifreUzunlugu} karakter olmalıdır.");
        if (!sifre.Any(char.IsDigit) || !sifre.Any(char.IsLetter))
            throw new IsKuraliException("Şifre en az bir harf ve bir rakam içermelidir.");
    }
}
