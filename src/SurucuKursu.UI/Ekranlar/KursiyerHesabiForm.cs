using SurucuKursu.Business;
using SurucuKursu.Business.Common;
using SurucuKursu.Business.Services;
using SurucuKursu.Entities.Entities;
using SurucuKursu.UI.Ortak;

namespace SurucuKursu.UI.Ekranlar;

/// <summary>
/// Kursiyerin giriş hesabı (yönetici ve sekreter). Hesap yoksa açılır, varsa durumu gösterilir
/// ve e-postaya yeni kod gönderilebilir. Kullanıcı adı her zaman kursiyerin T.C. Kimlik No'sudur.
/// </summary>
public class KursiyerHesabiForm : DiyalogFormu
{
    private readonly Oturum _oturum;
    private readonly int _kursiyerId;
    private readonly Kullanici? _hesap;
    private readonly TextBox _email;

    public KursiyerHesabiForm(Oturum oturum, int kursiyerId) : base("Giriş hesabı", "Kod Gönder")
    {
        _oturum = oturum;
        _kursiyerId = kursiyerId;

        using var servisler = new Servisler(oturum);
        Kursiyer kursiyer = servisler.Kursiyer.Getir(kursiyerId);
        _hesap = servisler.Kullanici.KursiyerHesabi(kursiyerId);

        _email = AlanEkle("E-posta", new TextBox { Text = _hesap?.Email ?? kursiyer.Email ?? "" });

        if (_hesap is null)
        {
            TamamDugmesi.Text = "Hesabı Aç ve Kod Gönder";
            AltBaslikYaz($"{kursiyer.AdSoyad} için henüz giriş hesabı yok.\n" +
                         $"Kullanıcı adı T.C. Kimlik No olacak: {kursiyer.TcNo}\n" +
                         "Kursiyerin e-postasına şifresini kendisinin belirleyeceği bir kod gönderilir.");
        }
        else
        {
            string dogrulama = _hesap.EmailDogrulandi ? "doğrulandı" : "henüz doğrulanmadı (şifre belirlenmedi)";
            AltBaslikYaz($"{kursiyer.AdSoyad}\n" +
                         $"Kullanıcı adı: {_hesap.KullaniciAdi}   ·   Hesap: {Metinler.AktifMi(_hesap.Aktif)}\n" +
                         $"E-posta {dogrulama}.\n" +
                         "Şifresini unuttuysa \"Kod Gönder\" ile e-postasına yeni kod gönderin.");
            EkDugmeEkle(_hesap.Aktif ? "Hesabı Pasif Yap" : "Hesabı Aktif Yap", AktiflikDegistir,
                        _hesap.Aktif ? DugmeTuru.Tehlike : DugmeTuru.Ikincil);
        }
        AltBaslikYaz(AltBaslikMetni + $"\n\nGönderim: {servisler.Kullanici.EpostaSaglayicisi}");
    }

    /// <summary>Kod gönderildiyse sonucu (arayüz bilgi mesajı gösterir).</summary>
    public KodGonderimSonucu? Sonuc { get; private set; }

    protected override void Kaydet()
    {
        using var servisler = new Servisler(_oturum);
        Sonuc = _hesap is null
            ? servisler.Kullanici.KursiyerHesabiOlustur(_kursiyerId, _email.Text)
            : servisler.Kullanici.KodGonder(_hesap.Id, _email.Text);
    }

    private void AktiflikDegistir()
    {
        bool yeni = !_hesap!.Aktif;
        if (!Mesaj.Onay(yeni ? "Hesap aktif yapılsın mı?" : "Hesap pasif yapılsın mı? Kursiyer giriş yapamaz."))
            return;

        using (var servisler = new Servisler(_oturum))
            servisler.Kullanici.AktiflikDegistir(_hesap.Id, yeni);
        Mesaj.Bilgi(yeni ? "Hesap aktif yapıldı." : "Hesap pasif yapıldı.");
        DialogResult = DialogResult.Cancel;
    }
}
