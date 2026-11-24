using SurucuKursu.Business;
using SurucuKursu.Business.Common;
using SurucuKursu.Business.Services;
using SurucuKursu.UI.Ortak;

namespace SurucuKursu.UI.Formlar;

/// <summary>
/// Sistemde hiç kullanıcı yokken (ilk açılış) gösterilir. Varsayılan bir yönetici şifresi
/// koda gömülmez; ilk yöneticiyi kurulumu yapan kişi kendisi belirler.
/// </summary>
public class IlkYoneticiForm : DiyalogFormu
{
    private readonly TextBox _kullaniciAdi;
    private readonly TextBox _sifre;
    private readonly TextBox _sifreTekrar;
    private readonly TextBox _email;

    public IlkYoneticiForm() : base("İlk kurulum", "Hesabı Oluştur", markali: true)
    {
        Text = "KursPilot – İlk Kurulum";
        AltBaslikYaz("Sistemde henüz kullanıcı yok. İlk yönetici hesabını oluşturun.\n" +
                     $"Şifre en az {KullaniciServisi.MinimumSifreUzunlugu} karakter olmalı, harf ve rakam içermelidir.");
        _kullaniciAdi = AlanEkle("Kullanıcı adı", new TextBox { Text = "yonetici" });
        _sifre = AlanEkle("Şifre", SifreKutusu());
        _sifreTekrar = AlanEkle("Şifre (tekrar)", SifreKutusu());
        _email = AlanEkle("E-posta", new TextBox { PlaceholderText = "(isteğe bağlı, şifremi unuttum için)" });
    }

    public string OlusturulanKullaniciAdi { get; private set; } = string.Empty;

    protected override void Kaydet()
    {
        if (_sifre.Text != _sifreTekrar.Text)
            throw new IsKuraliException("Girilen şifreler aynı değil.");

        using var servisler = new Servisler();
        OlusturulanKullaniciAdi = servisler.Kullanici.IlkYoneticiyiOlustur(_kullaniciAdi.Text, _sifre.Text, _email.Text).KullaniciAdi;
    }
}
