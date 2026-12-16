using SurucuKursu.Entities.Entities;
using SurucuKursu.Entities.Enums;

namespace SurucuKursu.Business.Common;

/// <summary>
/// Giriş yapmış kullanıcının bilgileri. Yalnızca KullaniciServisi.GirisYap ile oluşturulabilir
/// (internal constructor); arayüz bu nesneyi Servisler'e verir, servisler de yetkiyi buradan kontrol eder.
/// </summary>
public sealed class Oturum
{
    /// <summary>Oturum yalnızca iş katmanında (giriş yapılırken) oluşturulabilir; arayüz kendi başına oturum açamaz.</summary>
    internal Oturum(Kullanici kullanici)
    {
        KullaniciId = kullanici.Id;
        KullaniciAdi = kullanici.KullaniciAdi;
        Rol = kullanici.Rol;
        EgitmenId = kullanici.EgitmenId;
        KursiyerId = kullanici.KursiyerId;
        GorunenAd = kullanici.Egitmen?.AdSoyad ?? kullanici.Kursiyer?.AdSoyad ?? kullanici.KullaniciAdi;
    }

    public int KullaniciId { get; }
    public string KullaniciAdi { get; }
    public KullaniciRolu Rol { get; }

    /// <summary>Eğitmen hesabıysa ilgili eğitmenin Id'si, değilse null.</summary>
    public int? EgitmenId { get; }

    /// <summary>Kursiyer hesabıysa ilgili kursiyerin Id'si, değilse null.</summary>
    public int? KursiyerId { get; }

    /// <summary>Arayüzde gösterilecek ad (eğitmen/kursiyer için ad soyad).</summary>
    public string GorunenAd { get; }

    public string RolAdi => RolGorunenAdi(Rol);

    /// <summary>Kullanıcının rolünün verilen yetkiye sahip olup olmadığını söyler (menüde ekranları göstermek için).</summary>
    public bool YetkisiVar(Yetki yetki) => YetkiMatrisi.YetkisiVar(Rol, yetki);

    /// <summary>Kullanıcının yetkisi yoksa işlem durdurulur ve yetki hatası fırlatılır.</summary>
    public void YetkiGerekli(Yetki yetki)
    {
        if (!YetkisiVar(yetki))
            throw new YetkisizIslemException($"Bu işlem için yetkiniz yok ({RolAdi}).");
    }

    /// <summary>Rolün ekranda görünen Türkçe adını verir.</summary>
    public static string RolGorunenAdi(KullaniciRolu rol) => rol switch
    {
        KullaniciRolu.Yonetici => "Yönetici",
        KullaniciRolu.Sekreter => "Sekreter",
        KullaniciRolu.Egitmen => "Eğitmen",
        KullaniciRolu.Kursiyer => "Kursiyer",
        _ => rol.ToString()
    };
}
