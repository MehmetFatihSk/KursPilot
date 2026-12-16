using SurucuKursu.Business;
using SurucuKursu.UI.Ortak;

namespace SurucuKursu.UI.Formlar;

/// <summary>
/// "Şifremi unuttum": kullanıcı adı veya e-posta girilir, kayıtlı adrese kod gönderilir.
/// Güvenlik için hesap bulunsa da bulunmasa da aynı mesaj gösterilir.
/// </summary>
public class SifremiUnuttumForm : DiyalogFormu
{
    private readonly TextBox _kimlik;

    /// <summary>Kullanıcı adı veya e-posta girilen ve kod istenen pencere.</summary>
    public SifremiUnuttumForm(string? kullaniciAdi = null) : base("Şifremi unuttum", "Kod Gönder", markali: true)
    {
        Text = "KursPilot – Şifremi Unuttum";
        AltBaslikYaz("Kullanıcı adınızı (kursiyerler için T.C. Kimlik No) veya e-posta adresinizi yazın.\n" +
                     "Hesabınıza kayıtlı e-posta adresine 6 haneli bir kod gönderilir.");
        _kimlik = AlanEkle("Kullanıcı adı veya e-posta", new TextBox { Text = kullaniciAdi ?? "" });
    }

    /// <summary>Kod formuna aktarılan kullanıcı adı; e-posta yazıldıysa boş döner.</summary>
    public string GirilenKullaniciAdi => _kimlik.Text.Contains('@') ? "" : _kimlik.Text.Trim();

    /// <summary>Hesaba kayıtlı e-posta adresine şifre sıfırlama kodu gönderilir.</summary>
    protected override void Kaydet()
    {
        using var servisler = new Servisler();
        servisler.Kullanici.SifremiUnuttum(_kimlik.Text);
    }
}
