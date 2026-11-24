using SurucuKursu.Entities.Common;
using SurucuKursu.Entities.Enums;

namespace SurucuKursu.Entities.Entities;

/// <summary>
/// Uygulamaya giriş yapan kişi. Şifre düz metin değil, hash olarak saklanır.
/// Eğitmen ve kursiyer hesapları ilgili Egitmen / Kursiyer kaydına bağlıdır;
/// yönetici ve sekreter hesaplarında bu bağlantılar boştur.
/// </summary>
public class Kullanici : BaseEntity
{
    private string _kullaniciAdi = string.Empty;

    public string KullaniciAdi
    {
        get => _kullaniciAdi;
        set => _kullaniciAdi = Dogrula.ZorunluMetin(value, "Kullanıcı adı", 30).ToLowerInvariant();
    }

    public string SifreHash { get; set; } = string.Empty;

    private string? _email;

    /// <summary>Şifre belirleme ve "şifremi unuttum" kodlarının gönderildiği adres.</summary>
    public string? Email
    {
        get => _email;
        set => _email = Dogrula.Email(value);
    }

    /// <summary>Kullanıcı, e-postasına gelen kodu girerek adresin kendisine ait olduğunu kanıtladı mı?</summary>
    public bool EmailDogrulandi { get; set; }

    public KullaniciRolu Rol { get; set; } = KullaniciRolu.Sekreter;

    public bool Aktif { get; set; } = true;

    /// <summary>Rol = Egitmen ise hesabın ait olduğu eğitmen.</summary>
    public int? EgitmenId { get; set; }
    public Egitmen? Egitmen { get; set; }

    /// <summary>Rol = Kursiyer ise hesabın ait olduğu kursiyer.</summary>
    public int? KursiyerId { get; set; }
    public Kursiyer? Kursiyer { get; set; }
}
