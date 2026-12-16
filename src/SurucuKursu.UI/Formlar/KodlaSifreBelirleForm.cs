using SurucuKursu.Business;
using SurucuKursu.Business.Common;
using SurucuKursu.Business.Services;
using SurucuKursu.UI.Ortak;

namespace SurucuKursu.UI.Formlar;

/// <summary>
/// E-postaya gelen 6 haneli kodla şifre belirleme. Hem yeni açılan hesabın ilk şifresi
/// hem de "şifremi unuttum" sonrası yeni şifre bu ekrandan belirlenir.
/// </summary>
public class KodlaSifreBelirleForm : DiyalogFormu
{
    private readonly TextBox _kullaniciAdi;
    private readonly TextBox _kod;
    private readonly TextBox _sifre;
    private readonly TextBox _sifreTekrar;

    /// <summary>Kullanıcı adı, e-postaya gelen kod ve yeni şifrenin girildiği pencere.</summary>
    public KodlaSifreBelirleForm(string? kullaniciAdi = null) : base("Şifre belirle", "Şifreyi Kaydet", markali: true)
    {
        Text = "KursPilot – Doğrulama Kodu";
        AltBaslikYaz("E-postanıza gelen 6 haneli kodu ve yeni şifrenizi girin.\n" +
                     $"Şifre en az {KullaniciServisi.MinimumSifreUzunlugu} karakter olmalı, harf ve rakam içermelidir.");
        _kullaniciAdi = AlanEkle("Kullanıcı adı", new TextBox { Text = kullaniciAdi ?? "" });
        _kod = AlanEkle("Doğrulama kodu", new TextBox { MaxLength = KullaniciServisi.KodHaneSayisi, PlaceholderText = "123456" });
        _sifre = AlanEkle("Yeni şifre", SifreKutusu());
        _sifreTekrar = AlanEkle("Yeni şifre (tekrar)", SifreKutusu());
        _kod.KeyPress += (_, e) => e.Handled = !char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar);
    }

    public string KullaniciAdi => _kullaniciAdi.Text.Trim();

    /// <summary>İki şifre aynıysa kod kontrol edilir ve yeni şifre kaydedilir.</summary>
    protected override void Kaydet()
    {
        if (_sifre.Text != _sifreTekrar.Text)
            throw new IsKuraliException("Girilen şifreler aynı değil.");

        using var servisler = new Servisler();
        servisler.Kullanici.KodlaSifreBelirle(_kullaniciAdi.Text, _kod.Text, _sifre.Text);
    }

    /// <summary>Kullanıcı adı doluysa imleç kod kutusuna, boşsa kullanıcı adı kutusuna konur.</summary>
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        (_kullaniciAdi.Text.Length > 0 ? _kod : _kullaniciAdi).Focus();
    }
}
