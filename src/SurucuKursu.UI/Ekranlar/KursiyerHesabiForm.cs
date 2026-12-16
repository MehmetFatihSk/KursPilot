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

    /// <summary>Kursiyerin giriş hesabı penceresi: hesap yoksa açılır, varsa durumu gösterilir.</summary>
    public KursiyerHesabiForm(Oturum oturum, int kursiyerId)
        : base("Giriş hesabı", "Kod Gönder", sutunSayisi: 2, simge: Tema.Simgeler.Anahtar)
    {
        _oturum = oturum;
        _kursiyerId = kursiyerId;

        using var servisler = new Servisler(oturum);
        Kursiyer kursiyer = servisler.Kursiyer.Getir(kursiyerId);
        _hesap = servisler.Kullanici.KursiyerHesabi(kursiyerId);

        BilgiSatiriEkle("Kursiyer", kursiyer.AdSoyad);
        if (_hesap is null)
        {
            TamamDugmesi.Text = "Hesabı Aç ve Kod Gönder";
            AltBaslikYaz("Kursiyerin e-postasına, şifresini kendisinin belirleyeceği bir kod gönderilir.");
            BilgiSatiriEkle("Kullanıcı adı", $"{kursiyer.TcNo}  (T.C. Kimlik No)");
            BilgiSatiriEkle("Hesap", "Henüz açılmadı", Tema.Gri);
        }
        else
        {
            AltBaslikYaz("Şifresini unuttuysa \"Kod Gönder\" ile e-postasına yeni kod gönderin.");
            BilgiSatiriEkle("Kullanıcı adı", _hesap.KullaniciAdi);
            BilgiSatiriEkle("Hesap", Metinler.AktifMi(_hesap.Aktif), _hesap.Aktif ? Tema.Basari : Tema.Gri);
            BilgiSatiriEkle("E-posta durumu", _hesap.EmailDogrulandi ? "Doğrulandı" : "Doğrulanmadı (şifre belirlenmedi)",
                            _hesap.EmailDogrulandi ? Tema.Basari : Tema.Uyari);
            EkDugmeEkle(_hesap.Aktif ? "Hesabı Pasif Yap" : "Hesabı Aktif Yap", AktiflikDegistir,
                        _hesap.Aktif ? DugmeTuru.Tehlike : DugmeTuru.Ikincil);
        }
        BilgiSatiriEkle("Gönderim", servisler.Kullanici.EpostaSaglayicisi);

        _email = AlanEkle("E-posta", new TextBox { Text = _hesap?.Email ?? kursiyer.Email ?? "" }, tumSatir: true);
    }

    /// <summary>Kod gönderildiyse sonucu (arayüz bilgi mesajı gösterir).</summary>
    public KodGonderimSonucu? Sonuc { get; private set; }

    /// <summary>Hesap yoksa açılır, varsa yeni kod gönderilir.</summary>
    protected override void Kaydet()
    {
        using var servisler = new Servisler(_oturum);
        Sonuc = _hesap is null
            ? servisler.Kullanici.KursiyerHesabiOlustur(_kursiyerId, _email.Text)
            : servisler.Kullanici.KodGonder(_hesap.Id, _email.Text);
    }

    /// <summary>Onay alınırsa kursiyerin hesabı aktif veya pasif yapılır.</summary>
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
