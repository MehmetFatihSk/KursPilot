using SurucuKursu.Business;
using SurucuKursu.Business.Common;
using SurucuKursu.UI.Ortak;

namespace SurucuKursu.UI.Formlar;

/// <summary>Giriş yapmış kullanıcının kendi şifresini değiştirmesi.</summary>
public class SifreDegistirForm : DiyalogFormu
{
    private readonly Oturum _oturum;
    private readonly TextBox _eskiSifre;
    private readonly TextBox _yeniSifre;
    private readonly TextBox _yeniSifreTekrar;

    public SifreDegistirForm(Oturum oturum) : base("Şifremi değiştir", "Değiştir", simge: Tema.Simgeler.Anahtar)
    {
        _oturum = oturum;
        _eskiSifre = AlanEkle("Mevcut şifre:", SifreKutusu());
        _yeniSifre = AlanEkle("Yeni şifre:", SifreKutusu());
        _yeniSifreTekrar = AlanEkle("Yeni şifre (tekrar):", SifreKutusu());
    }

    protected override void Kaydet()
    {
        if (_yeniSifre.Text != _yeniSifreTekrar.Text)
            throw new IsKuraliException("Girilen yeni şifreler aynı değil.");

        using var servisler = new Servisler(_oturum);
        servisler.Kullanici.SifremiDegistir(_eskiSifre.Text, _yeniSifre.Text);
    }
}
