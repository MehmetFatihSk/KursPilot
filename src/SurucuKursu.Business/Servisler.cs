using Microsoft.EntityFrameworkCore;
using SurucuKursu.Business.Common;
using SurucuKursu.Business.Eposta;
using SurucuKursu.Business.Services;
using SurucuKursu.DataAccess;
using SurucuKursu.DataAccess.Repositories;
using SurucuKursu.DataAccess.Seed;
using SurucuKursu.Entities.Common;
using E = SurucuKursu.Entities.Entities;

namespace SurucuKursu.Business;

/// <summary>
/// Arayüzün iş katmanına tek giriş noktası.
/// Tüm servisler aynı DbContext'i ve aynı oturumu paylaşır; bir form açılırken oluşturulur,
/// kapanırken Dispose edilir:
/// <code>
/// using var servisler = new Servisler(oturum);
/// var liste = servisler.Kursiyer.Listele();
/// </code>
/// Giriş ekranında oturum henüz yoktur: <c>new Servisler()</c> ile yalnızca giriş işlemleri yapılabilir.
/// Servisler ilk kullanıldıklarında oluşturulur (lazy).
/// </summary>
public sealed class Servisler : IDisposable
{
    private readonly SurucuKursuDbContext _context;

    private EhliyetSinifiServisi? _ehliyetSinifi;
    private KursiyerServisi? _kursiyer;
    private EgitmenServisi? _egitmen;
    private AracServisi? _arac;
    private DireksiyonDersiServisi? _ders;
    private SinavServisi? _sinav;
    private OdemeServisi? _odeme;
    private KullaniciServisi? _kullanici;
    private DersHatirlatmaServisi? _hatirlatma;
    private IstatistikServisi? _istatistik;

    /// <summary>Bütün servislerin paylaşacağı veritabanı bağlantısı burada açılır.</summary>
    public Servisler(Oturum? oturum = null)
    {
        Oturum = oturum;
        _context = SurucuKursuDbContextFactory.Olustur();
    }

    /// <summary>Giriş yapmış kullanıcı (giriş ekranında null).</summary>
    public Oturum? Oturum { get; }

    public EhliyetSinifiServisi EhliyetSinifi => _ehliyetSinifi ??= new(Repo<E.EhliyetSinifi>(), Oturum);

    public KursiyerServisi Kursiyer => _kursiyer ??= new(
        Repo<E.Kursiyer>(), Repo<E.EhliyetSinifi>(), Repo<E.Kullanici>(), Oturum);

    public EgitmenServisi Egitmen => _egitmen ??= new(Repo<E.Egitmen>(), Repo<E.Kullanici>(), Oturum);

    public AracServisi Arac => _arac ??= new(
        Repo<E.Arac>(), Repo<E.EhliyetSinifi>(), Repo<E.Sinav>(), Oturum);

    public DireksiyonDersiServisi Ders => _ders ??= new(
        Repo<E.DireksiyonDersi>(), Repo<E.Kursiyer>(), Repo<E.Egitmen>(), Repo<E.Arac>(), Oturum);

    public SinavServisi Sinav => _sinav ??= new(
        Repo<E.Sinav>(), Repo<E.Kursiyer>(), Repo<E.Arac>(), Oturum);

    public OdemeServisi Odeme => _odeme ??= new(Repo<E.Odeme>(), Repo<E.Kursiyer>(), Repo<E.Kullanici>(), EpostaFabrikasi.Olustur(), Oturum);

    // E-posta servisi ayarlara göre seçilir (Gmail/SMTP veya test klasörü) ve servise dışarıdan verilir
    public KullaniciServisi Kullanici => _kullanici ??= new(
        Repo<E.Kullanici>(), Repo<E.Egitmen>(), Repo<E.Kursiyer>(), Repo<E.DogrulamaKodu>(),
        EpostaFabrikasi.Olustur(), Oturum);

    public IstatistikServisi Istatistik => _istatistik ??= new(
        Repo<E.Kursiyer>(), Repo<E.Odeme>(), Repo<E.DireksiyonDersi>(), Repo<E.Sinav>(), Oturum);

    public DersHatirlatmaServisi Hatirlatma => _hatirlatma ??= new(
        Repo<E.DireksiyonDersi>(), Repo<E.Kullanici>(), EpostaFabrikasi.Olustur(), Oturum);

    private Repository<T> Repo<T>() where T : BaseEntity => new(_context);

    /// <summary>
    /// Uygulama açılışında çağrılır: veritabanı yoksa oluşturur, bekleyen migration'ları uygular,
    /// veritabanı boşsa örnek verileri yükler.
    /// </summary>
    public static void VeritabaniniHazirla()
    {
        using var context = SurucuKursuDbContextFactory.Olustur();
        context.Database.Migrate();
        OrnekVeri.BosIseYukle(context);
    }

    /// <summary>İş bitince veritabanı bağlantısı kapatılır (using bloğu bitince otomatik çağrılır).</summary>
    public void Dispose() => _context.Dispose();
}
