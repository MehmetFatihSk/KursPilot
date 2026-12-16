using SurucuKursu.Business;
using SurucuKursu.Business.Common;
using SurucuKursu.UI.Ortak;

namespace SurucuKursu.UI.Formlar;

/// <summary>
/// Giriş ekranı. Başarılı girişte <see cref="Oturum"/> doldurulur ve form OK ile kapanır.
/// Kursiyerler kullanıcı adı olarak T.C. Kimlik No'larını yazar.
/// Altındaki bağlantılarla şifre sıfırlama kodu istenir veya gelen kodla şifre belirlenir.
/// </summary>
public class GirisForm : DiyalogFormu
{
    private readonly TextBox _kullaniciAdi;
    private readonly TextBox _sifre;

    /// <summary>Giriş penceresi: kullanıcı adı ve şifre alanları, "Şifremi unuttum" ve "Doğrulama kodum var" bağlantıları.</summary>
    public GirisForm() : base("Hoş geldiniz", "Giriş Yap", markali: true)
    {
        Text = "KursPilot – Giriş";
        AltBaslikYaz("Devam etmek için hesabınızla giriş yapın.\nKursiyerler kullanıcı adı olarak T.C. Kimlik No'larını girer.");
        _kullaniciAdi = AlanEkle("Kullanıcı adı", new TextBox());
        _sifre = AlanEkle("Şifre", SifreKutusu());
        BaglantiEkle("Şifremi unuttum", SifremiUnuttum);
        BaglantiEkle("Doğrulama kodum var", () => KodlaSifreBelirle(_kullaniciAdi.Text.Trim()));
        IptalDugmesi.Text = "Çıkış";
    }

    /// <summary>Giriş başarılıysa açılan oturum.</summary>
    public Oturum? Oturum { get; private set; }

    /// <summary>Giriş bilgileri iş katmanında kontrol edilir; başarılıysa oturum oluşur.</summary>
    protected override void Kaydet()
    {
        // Giriş ekranında henüz oturum yoktur: Servisler parametresiz oluşturulur
        using var servisler = new Servisler();
        Oturum = servisler.Kullanici.GirisYap(_kullaniciAdi.Text, _sifre.Text);
    }

    /// <summary>Şifre sıfırlama kodu isteme penceresini açar; kod gönderilince kod girme penceresine geçilir.</summary>
    private void SifremiUnuttum()
    {
        using var form = new SifremiUnuttumForm(_kullaniciAdi.Text.Trim());
        if (form.ShowDialog(this) != DialogResult.OK)
            return;

        // Hangi hesapların var olduğunun anlaşılmaması için hesap bulunsa da bulunmasa da aynı mesaj gösterilir
        Mesaj.Bilgi("Bu bilgilere ait bir hesap ve kayıtlı e-posta adresi varsa, doğrulama kodu gönderildi.\n" +
                    "E-postanızı kontrol edin; kod 15 dakika geçerlidir.");
        KodlaSifreBelirle(form.GirilenKullaniciAdi);
    }

    /// <summary>E-postaya gelen kodla yeni şifre belirleme penceresini açar.</summary>
    private void KodlaSifreBelirle(string kullaniciAdi)
    {
        using var form = new KodlaSifreBelirleForm(kullaniciAdi);
        if (form.ShowDialog(this) != DialogResult.OK)
            return;

        Mesaj.Bilgi("Şifreniz belirlendi. Yeni şifrenizle giriş yapabilirsiniz.");
        _kullaniciAdi.Text = form.KullaniciAdi;
        _sifre.Clear();
        _sifre.Focus();
    }

    /// <summary>Pencere açılınca imleç kullanıcı adı kutusuna konur.</summary>
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _kullaniciAdi.Focus();
    }
}
