using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using SurucuKursu.Business.Common;
using SurucuKursu.Business.Eposta;
using SurucuKursu.Business.Security;
using SurucuKursu.DataAccess.Repositories;
using SurucuKursu.Entities.Entities;
using SurucuKursu.Entities.Enums;

namespace SurucuKursu.Business.Services;

/// <summary>E-posta ile kod gönderildikten sonra arayüze dönen bilgi.</summary>
public sealed record KodGonderimSonucu(string Eposta, bool GercekGonderim, string SaglayiciAdi);

/// <summary>
/// Giriş, hesap açma, e-posta ile doğrulama ve şifre işlemleri.
///
/// Hesap türleri: Yönetici / Sekreter (personel), Eğitmen (bir Egitmen kaydına bağlı),
/// Kursiyer (bir Kursiyer kaydına bağlı, kullanıcı adı T.C. Kimlik No'dur).
///
/// Şifre hiçbir zaman e-postayla gönderilmez. Hesap açılınca kullanıcının e-postasına
/// 6 haneli tek kullanımlık bir kod gider; kullanıcı kodu girip şifresini kendisi belirler.
/// "Şifremi unuttum" da aynı yolla çalışır. Kodlar hash'lenerek saklanır, süreleri ve
/// deneme hakları sınırlıdır.
///
/// Yetki: personel hesapları yalnızca yönetici (KullaniciYonet); kursiyer hesapları
/// yönetici ve sekreter (KursiyerHesabiYonet). Hangi yetkinin gerektiği işlemin yapıldığı
/// hesaba göre belirlenir: sekreter bir yöneticinin şifresini sıfırlayamaz.
/// </summary>
public class KullaniciServisi : ServisBase<Kullanici>
{
    public const int MinimumSifreUzunlugu = 6;
    public const int KodHaneSayisi = 6;
    public const int EnFazlaKodDenemesi = 5;
    public static readonly TimeSpan EtkinlestirmeKoduSuresi = TimeSpan.FromHours(48);
    public static readonly TimeSpan SifirlamaKoduSuresi = TimeSpan.FromMinutes(15);
    /// <summary>Aynı hesaba art arda kod gönderilmesini engeller (e-posta kotası ve kötüye kullanım).</summary>
    public static readonly TimeSpan KodBeklemeSuresi = TimeSpan.FromMinutes(1);

    private readonly IRepository<Egitmen> _egitmenRepo;
    private readonly IRepository<Kursiyer> _kursiyerRepo;
    private readonly IRepository<DogrulamaKodu> _kodRepo;
    private readonly IEpostaServisi _eposta;

    /// <summary>Hesap işlemleri için gereken tablolar ve e-posta servisi dışarıdan verilir.</summary>
    public KullaniciServisi(IRepository<Kullanici> repo, IRepository<Egitmen> egitmenRepo,
                            IRepository<Kursiyer> kursiyerRepo, IRepository<DogrulamaKodu> kodRepo,
                            IEpostaServisi eposta, Oturum? oturum)
        : base(repo, oturum)
    {
        _egitmenRepo = egitmenRepo;
        _kursiyerRepo = kursiyerRepo;
        _kodRepo = kodRepo;
        _eposta = eposta;
    }

    protected override string VarlikAdi => "Kullanıcı";
    protected override Yetki OkumaYetkisi => Yetki.KullaniciYonet;
    protected override Yetki YazmaYetkisi => Yetki.KullaniciYonet;

    /// <summary>E-postaların nasıl gönderildiği (arayüzde bilgi olarak gösterilir).</summary>
    public string EpostaSaglayicisi => _eposta.SaglayiciAdi;

    /// <summary>Kullanıcılar eğitmen ve kursiyer bilgileriyle birlikte, role göre sıralı listelenir.</summary>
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
        Kullanici? kullanici = AdaGoreBul(kullaniciAdi);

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

    // ---------- Hesap açma ----------

    /// <summary>
    /// Sistemde hiç kullanıcı yokken ilk yöneticiyi oluşturur (oturum gerektirmez).
    /// İlk kurulumda e-posta ayarı olmayabileceği için şifre doğrudan belirlenir; e-posta isteğe bağlıdır.
    /// </summary>
    public Kullanici IlkYoneticiyiOlustur(string kullaniciAdi, string sifre, string? email = null)
    {
        if (!HicKullaniciYokMu())
            throw new YetkisizIslemException("Sistemde zaten kullanıcı var. Yeni hesapları yönetici oluşturur.");
        SifreKurallari(sifre);

        var kullanici = new Kullanici
        {
            KullaniciAdi = kullaniciAdi,
            Email = email,
            SifreHash = SifreHasher.Hashle(sifre),
            Rol = KullaniciRolu.Yonetici
        };
        EkleIslemi(kullanici);
        return kullanici;
    }

    /// <summary>Yönetici veya sekreter hesabı açar ve e-postasına şifre belirleme kodu gönderir.</summary>
    public KodGonderimSonucu PersonelHesabiOlustur(string kullaniciAdi, string email, KullaniciRolu rol)
    {
        YetkiGerekli(Yetki.KullaniciYonet);
        if (rol is not (KullaniciRolu.Yonetici or KullaniciRolu.Sekreter))
            throw new IsKuraliException("Eğitmen ve kursiyer hesapları kendi kayıtları üzerinden açılır.");

        return HesapAc(new Kullanici { KullaniciAdi = kullaniciAdi, Rol = rol }, email);
    }

    /// <summary>Kayıtlı bir eğitmen için giriş hesabı açılır ve e-postasına doğrulama kodu gönderilir.</summary>
    public KodGonderimSonucu EgitmenHesabiOlustur(int egitmenId, string kullaniciAdi, string email)
    {
        YetkiGerekli(Yetki.KullaniciYonet);
        return HesapAc(new Kullanici { KullaniciAdi = kullaniciAdi, Rol = KullaniciRolu.Egitmen, EgitmenId = egitmenId }, email);
    }

    /// <summary>Kursiyer hesabı; kullanıcı adı otomatik olarak kursiyerin T.C. Kimlik No'su olur.</summary>
    public KodGonderimSonucu KursiyerHesabiOlustur(int kursiyerId, string email)
    {
        YetkiGerekli(Yetki.KursiyerHesabiYonet);
        Kursiyer kursiyer = _kursiyerRepo.GetirId(kursiyerId)
            ?? throw new IsKuraliException("Kursiyer bulunamadı.");

        return HesapAc(new Kullanici { KullaniciAdi = kursiyer.TcNo, Rol = KullaniciRolu.Kursiyer, KursiyerId = kursiyerId }, email);
    }

    /// <summary>Kursiyerin hesabı (yoksa null). Kursiyer kartında hesap durumunu göstermek için.</summary>
    public Kullanici? KursiyerHesabi(int kursiyerId)
    {
        YetkiGerekli(Yetki.KursiyerHesabiYonet);
        return Repo.Sorgula().Include(k => k.Kursiyer).FirstOrDefault(k => k.KursiyerId == kursiyerId);
    }

    // ---------- Kod gönderme ve şifre belirleme ----------

    /// <summary>
    /// Yönetici/sekreterin bir hesaba kod göndermesi. Şifresini hiç belirlememiş hesaba etkinleştirme,
    /// diğerlerine sıfırlama kodu gider. E-posta değiştiyse önce yeni adres kaydedilir.
    /// </summary>
    public KodGonderimSonucu KodGonder(int kullaniciId, string? yeniEmail = null)
    {
        Kullanici kullanici = DetayliGetir(kullaniciId);
        HesapYetkisiGerekli(kullanici);

        if (yeniEmail is not null && !string.Equals(yeniEmail.Trim(), kullanici.Email, StringComparison.OrdinalIgnoreCase))
        {
            kullanici.Email = yeniEmail;              // doğrulama entity'de (geçerli adres mi)
            kullanici.EmailDogrulandi = false;        // yeni adres henüz kanıtlanmadı
            Kaydet();
        }

        if (string.IsNullOrWhiteSpace(kullanici.Email))
            throw new IsKuraliException("Bu hesabın e-posta adresi yok. Önce bir e-posta adresi girin.");
        if (SonKodYeniMi(kullanici.Id))
            throw new IsKuraliException("Bu hesaba az önce kod gönderildi. Yeni kod için 1 dakika bekleyin.");

        return KodOlusturVeGonder(kullanici, kullanici.EmailDogrulandi ? KodAmaci.SifreSifirlama : KodAmaci.HesapEtkinlestirme);
    }

    /// <summary>
    /// Giriş ekranındaki "Şifremi unuttum". Oturum gerektirmez.
    /// Hesap bulunsa da bulunmasa da aynı sonuç döner: dışarıdan biri hangi kullanıcı adlarının
    /// sistemde olduğunu bu yolla öğrenemez. Gönderim yalnızca kayıtlı e-posta adresine yapılır.
    /// </summary>
    public void SifremiUnuttum(string kullaniciAdiVeyaEposta)
    {
        string aranan = (kullaniciAdiVeyaEposta ?? "").Trim();
        if (aranan.Length == 0)
            throw new IsKuraliException("Lütfen kullanıcı adınızı veya e-posta adresinizi yazın.");

        Kullanici? kullanici = AdaGoreBul(aranan)
            ?? Repo.Sorgula().Include(k => k.Egitmen).Include(k => k.Kursiyer)
                   .FirstOrDefault(k => k.Email != null && k.Email.ToLower() == aranan.ToLower());

        if (kullanici is null || !kullanici.Aktif || string.IsNullOrWhiteSpace(kullanici.Email) || SonKodYeniMi(kullanici.Id))
            return;   // sonuç dışarıdan ayırt edilemediği için sessizce çıkılır

        // Kullanıcının kendi isteği her zaman "şifre sıfırlama"dır (15 dakika geçerli)
        KodOlusturVeGonder(kullanici, KodAmaci.SifreSifirlama);
    }

    /// <summary>
    /// E-postaya gelen kodla yeni şifre belirler. Başarılı olursa e-posta adresi de doğrulanmış sayılır
    /// (kodu alabilen kişi o adresin sahibidir). Oturum gerektirmez.
    /// </summary>
    public void KodlaSifreBelirle(string kullaniciAdi, string kod, string yeniSifre)
    {
        const string GecersizKod = "Kod hatalı veya süresi dolmuş. Gerekirse 'Şifremi unuttum' ile yeni kod isteyin.";

        Kullanici? kullanici = AdaGoreBul(kullaniciAdi);
        if (kullanici is null)
            throw new IsKuraliException(GecersizKod);

        DateTime simdi = DateTime.Now;
        DogrulamaKodu? kayit = _kodRepo.Sorgula()
            .Where(d => d.KullaniciId == kullanici.Id && !d.Kullanildi)
            .OrderByDescending(d => d.OlusturmaTarihi)
            .FirstOrDefault();

        if (kayit is null || !kayit.GecerliMi(simdi, EnFazlaKodDenemesi))
            throw new IsKuraliException(GecersizKod);

        if (!SifreHasher.Dogrula((kod ?? "").Trim(), kayit.KodHash))
        {
            kayit.HataliDeneme++;
            _kodRepo.Kaydet();
            int kalan = EnFazlaKodDenemesi - kayit.HataliDeneme;
            throw new IsKuraliException(kalan > 0
                ? $"Kod hatalı. Kalan deneme hakkı: {kalan}."
                : "Kod çok kez hatalı girildi ve geçersiz oldu. Yeni kod isteyin.");
        }

        SifreKurallari(yeniSifre);
        kullanici.SifreHash = SifreHasher.Hashle(yeniSifre);
        kullanici.EmailDogrulandi = true;

        // Bu kod ve hesabın kullanılmamış diğer kodları artık geçersiz
        foreach (DogrulamaKodu d in _kodRepo.Sorgula().Where(d => d.KullaniciId == kullanici.Id && !d.Kullanildi))
            d.Kullanildi = true;
        Kaydet();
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

    /// <summary>Hesap aktif veya pasif yapılır; kişi kendi hesabını ve son yönetici hesabını pasif yapamaz.</summary>
    public void AktiflikDegistir(int kullaniciId, bool aktif)
    {
        Kullanici kullanici = KayitGetir(kullaniciId);
        HesapYetkisiGerekli(kullanici);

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

    /// <summary>Aynı kullanıcı adıyla ikinci hesap açılamaz.</summary>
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

    /// <summary>Kişi kendi hesabını ve sistemdeki son yöneticiyi silemez.</summary>
    protected override void SilmeOncesiKontrol(Kullanici kullanici)
    {
        if (kullanici.Id == Oturum!.KullaniciId)
            throw new IsKuraliException("Kendi hesabınızı silemezsiniz.");
        SonYoneticiKontrolu(kullanici);

        // Yabancı anahtar kısıtı nedeniyle hesaba ait doğrulama kodları da silinir
        foreach (DogrulamaKodu d in _kodRepo.Sorgula().Where(d => d.KullaniciId == kullanici.Id).ToList())
            _kodRepo.Sil(d);
    }

    /// <summary>
    /// İşlem yapılan hesaba göre gereken yetki: kursiyer hesabı için KursiyerHesabiYonet,
    /// personel hesabı için KullaniciYonet. Böylece sekreter, yönetici hesabının şifresini sıfırlayamaz.
    /// </summary>
    private void HesapYetkisiGerekli(Kullanici hedef) =>
        YetkiGerekli(hedef.Rol == KullaniciRolu.Kursiyer ? Yetki.KursiyerHesabiYonet : Yetki.KullaniciYonet);

    /// <summary>Sistemde en az bir aktif yönetici kalması sağlanır.</summary>
    private void SonYoneticiKontrolu(Kullanici kullanici)
    {
        bool sonYonetici = kullanici.Rol == KullaniciRolu.Yonetici &&
                           !Repo.VarMi(k => k.Rol == KullaniciRolu.Yonetici && k.Aktif && k.Id != kullanici.Id);
        if (sonYonetici)
            throw new IsKuraliException("Sistemdeki son aktif yönetici silinemez veya pasif yapılamaz.");
    }

    /// <summary>
    /// Yeni hesabı kaydeder ve etkinleştirme kodu gönderir. Hesabın şifresi rastgele ve kimsenin
    /// bilmediği bir değerdir; kullanıcı kodu girene kadar hesapla giriş yapılamaz.
    /// </summary>
    private KodGonderimSonucu HesapAc(Kullanici kullanici, string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new IsKuraliException("Şifre belirleme kodu gönderebilmek için e-posta adresi gereklidir.");

        kullanici.Email = email;
        kullanici.SifreHash = SifreHasher.Hashle(Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
        EkleIslemi(kullanici);

        try
        {
            return KodOlusturVeGonder(DetayliGetir(kullanici.Id), KodAmaci.HesapEtkinlestirme);
        }
        catch (EpostaException ex)
        {
            throw new EpostaException($"Hesap açıldı ancak e-posta gönderilemedi: {ex.Message}\n" +
                                      "Sorun giderildikten sonra hesaba yeniden kod gönderebilirsiniz.", ex);
        }
    }

    /// <summary>Yeni doğrulama kodu üretilir, hash'lenerek saklanır ve e-postayla gönderilir; eski kodlar geçersiz olur.</summary>
    private KodGonderimSonucu KodOlusturVeGonder(Kullanici kullanici, KodAmaci amac)
    {
        // Hesabın önceki kullanılmamış kodları geçersiz olur: geçerli olan hep en son gönderilendir
        foreach (DogrulamaKodu eski in _kodRepo.Sorgula().Where(d => d.KullaniciId == kullanici.Id && !d.Kullanildi))
            eski.Kullanildi = true;

        string kod = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");   // tahmin edilemez rastgele sayı
        TimeSpan sure = amac == KodAmaci.HesapEtkinlestirme ? EtkinlestirmeKoduSuresi : SifirlamaKoduSuresi;
        var kayit = new DogrulamaKodu
        {
            KullaniciId = kullanici.Id,
            Amac = amac,
            KodHash = SifreHasher.Hashle(kod),
            SonKullanmaZamani = DateTime.Now.Add(sure)
        };
        _kodRepo.Ekle(kayit);
        Kaydet();

        try
        {
            _eposta.Gonder(Mesaj(kullanici, amac, kod, sure));
        }
        catch
        {
            // Gönderilemeyen kod kullanılamayacağı ve bekleme süresini başlatmaması gerektiği için silinir
            _kodRepo.Sil(kayit);
            Kaydet();
            throw;
        }

        return new KodGonderimSonucu(kullanici.Email!, _eposta.GercekGonderim, _eposta.SaglayiciAdi);
    }

    /// <summary>Doğrulama kodu e-postasının içeriği (hesap açma veya şifre sıfırlama) hazırlanır.</summary>
    private static EpostaMesaji Mesaj(Kullanici kullanici, KodAmaci amac, string kod, TimeSpan sure)
    {
        string ad = kullanici.Kursiyer?.Ad ?? kullanici.Egitmen?.Ad ?? kullanici.KullaniciAdi;
        string sureMetni = sure.TotalHours >= 1 ? $"{sure.TotalHours:0} saat" : $"{sure.TotalMinutes:0} dakika";

        bool hesapAcildi = amac == KodAmaci.HesapEtkinlestirme;
        var icerik = new EpostaIcerigi(
            Baslik: hesapAcildi ? "Hesabınız açıldı" : "Şifre sıfırlama kodunuz",
            Selam: $"Merhaba {ad},",
            Paragraflar: new[]
            {
                hesapAcildi
                    ? "KursPilot hesabınız açıldı. Şifrenizi belirlemek için aşağıdaki kodu kullanın."
                    : "Şifre sıfırlama talebiniz alındı. Yeni şifrenizi belirlemek için aşağıdaki kodu kullanın.",
                "Uygulamanın giriş ekranında \"Doğrulama kodum var\" bağlantısına tıklayıp kullanıcı adınızı, " +
                "bu kodu ve yeni şifrenizi girin."
            })
        {
            Kod = kod,
            Bilgiler = new[]
            {
                new EpostaBilgisi("Kullanıcı adınız", kullanici.KullaniciAdi),
                new EpostaBilgisi("Kodun geçerlilik süresi", sureMetni)
            },
            Not = "Kod yalnızca bir kez kullanılabilir. Bu işlemi siz istemediyseniz bu e-postayı dikkate almayın; şifreniz değişmez."
        };

        string konu = hesapAcildi ? "KursPilot – Hesabınız açıldı" : "KursPilot – Şifre sıfırlama kodunuz";
        return EpostaSablonu.Mesaj(kullanici.Email!, konu, icerik);
    }

    /// <summary>Son bir dakika içinde kod gönderildiyse true döner (art arda kod istenmesini önlemek için).</summary>
    private bool SonKodYeniMi(int kullaniciId)
    {
        DateTime sinir = DateTime.Now - KodBeklemeSuresi;
        return _kodRepo.VarMi(d => d.KullaniciId == kullaniciId && d.OlusturmaTarihi > sinir);
    }

    /// <summary>Kullanıcı, kullanıcı adına göre (küçük harfe çevrilerek) bulunur.</summary>
    private Kullanici? AdaGoreBul(string kullaniciAdi)
    {
        string ad = (kullaniciAdi ?? "").Trim().ToLowerInvariant();
        return Repo.Sorgula()
            .Include(k => k.Egitmen)
            .Include(k => k.Kursiyer)
            .FirstOrDefault(k => k.KullaniciAdi == ad);
    }

    /// <summary>Kullanıcı, eğitmen ve kursiyer bilgileriyle birlikte getirilir.</summary>
    private Kullanici DetayliGetir(int id) =>
        Repo.Sorgula().Include(k => k.Egitmen).Include(k => k.Kursiyer).FirstOrDefault(k => k.Id == id)
        ?? throw new IsKuraliException($"Kullanıcı bulunamadı (Id: {id}).");

    /// <summary>Şifre en az belirlenen uzunlukta olmalı, harf ve rakam içermelidir.</summary>
    private static void SifreKurallari(string sifre)
    {
        if (string.IsNullOrEmpty(sifre) || sifre.Length < MinimumSifreUzunlugu)
            throw new IsKuraliException($"Şifre en az {MinimumSifreUzunlugu} karakter olmalıdır.");
        if (!sifre.Any(char.IsDigit) || !sifre.Any(char.IsLetter))
            throw new IsKuraliException("Şifre en az bir harf ve bir rakam içermelidir.");
    }
}
