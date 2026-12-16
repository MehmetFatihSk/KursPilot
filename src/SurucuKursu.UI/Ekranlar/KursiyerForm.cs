using SurucuKursu.Business;
using SurucuKursu.Business.Common;
using SurucuKursu.Entities.Entities;
using SurucuKursu.Entities.Enums;
using SurucuKursu.UI.Ortak;

namespace SurucuKursu.UI.Ekranlar;

/// <summary>
/// Kursiyer kartı: yeni kayıt, düzenleme veya (eğitmen için) yalnızca görüntüleme.
/// Doğrulama entity'de (T.C. algoritması, telefon biçimi...), iş kuralları serviste
/// (yaş sınırı, aynı T.C. ile ikinci kayıt...) yapılır; form yalnızca değerleri aktarır.
/// </summary>
public class KursiyerForm : DiyalogFormu
{
    private readonly Oturum _oturum;
    private readonly int? _kursiyerId;

    private readonly TextBox _tcNo;
    private readonly TextBox _ad;
    private readonly TextBox _soyad;
    private readonly TextBox _telefon;
    private readonly TextBox _email;
    private readonly DateTimePicker _dogumTarihi;
    private readonly ComboBox _sinif;
    private readonly DateTimePicker _kayitTarihi;
    private readonly ComboBox _durum;

    /// <summary>Kursiyer ekleme, düzenleme veya görüntüleme penceresi; kayıtlı kursiyerde "Ödeme Al" ve "Giriş Hesabı" düğmeleri de vardır.</summary>
    public KursiyerForm(Oturum oturum, int? kursiyerId, bool saltOkunur)
        : base(kursiyerId is null ? "Yeni kursiyer" : saltOkunur ? "Kursiyer bilgileri" : "Kursiyeri düzenle", "Kaydet", sutunSayisi: 2, simge: Tema.Simgeler.Kisiler)
    {
        _oturum = oturum;
        _kursiyerId = kursiyerId;

        // Etiket metinleri, entity'nin DogrulamaException.AlanAdi değerleriyle aynıdır
        _tcNo = AlanEkle("T.C. Kimlik No:", new TextBox { MaxLength = 11 });
        _ad = AlanEkle("Ad:", new TextBox { MaxLength = 50 });
        _soyad = AlanEkle("Soyad:", new TextBox { MaxLength = 50 });
        _telefon = AlanEkle("Telefon:", new TextBox { MaxLength = 15, PlaceholderText = "05XX XXX XX XX" });
        _email = AlanEkle("E-posta:", new TextBox { MaxLength = 100, PlaceholderText = "(isteğe bağlı)" });
        _dogumTarihi = AlanEkle("Doğum tarihi:", TarihSecici());
        _sinif = AlanEkle("Ehliyet sınıfı:", SecimKutusu());
        _kayitTarihi = AlanEkle("Kayıt tarihi:", TarihSecici());
        _durum = AlanEkle("Durum:", SecimKutusu());
        _durum.Items.AddRange(Metinler.DurumSecenekleri());

        Yukle();
        if (saltOkunur)
            SaltOkunurYap();

        // Kayıtlı kursiyer için giriş hesabı açma / kod gönderme (yönetici ve sekreter)
        if (kursiyerId is int id && oturum.YetkisiVar(Yetki.KursiyerHesabiYonet))
            EkDugmeEkle("Giriş Hesabı", () => GirisHesabi(id));

        // Kayıtlı kursiyerden doğrudan ödeme alma (yönetici ve sekreter)
        if (kursiyerId is int kid && oturum.YetkisiVar(Yetki.OdemeAl))
            EkDugmeEkle("Ödeme Al", () => OdemeAl(kid));
    }

    /// <summary>Bu kursiyer için ödeme alma penceresini açar.</summary>
    private void OdemeAl(int kursiyerId)
    {
        using var form = new OdemeForm(_oturum, null, kursiyerId);
        if (form.ShowDialog(this) == DialogResult.OK)
            Mesaj.Bilgi("Ödeme kaydedildi." + (form.Bilgilendirme is null ? "" : "\n\n" + form.Bilgilendirme));
    }

    /// <summary>Kursiyerin giriş hesabı penceresini açar; kod gönderildiyse bildirilir.</summary>
    private void GirisHesabi(int kursiyerId)
    {
        using var form = new KursiyerHesabiForm(_oturum, kursiyerId);
        if (form.ShowDialog(this) == DialogResult.OK && form.Sonuc is { } sonuc)
            Bildirim.KodGonderildi(sonuc);
    }

    /// <summary>Kaydedilen kursiyerin Id'si; liste ekranı yeni kaydı seçmek için kullanır.</summary>
    public int KaydedilenId { get; private set; }

    /// <summary>Ehliyet sınıfları ve (düzenlemede) kursiyerin bilgileri forma yüklenir.</summary>
    private void Yukle()
    {
        using var servisler = new Servisler(_oturum);

        List<EhliyetSinifi> siniflar = servisler.EhliyetSinifi.Listele();
        _sinif.Items.AddRange(siniflar.Select(s => new Metinler.Secenek<int>($"{s.Kod} – {s.Aciklama}", s.Id)).ToArray());

        if (_kursiyerId is not int id)
        {
            // Yeni kayıt için makul varsayılanlar
            _dogumTarihi.Value = DateTime.Today.AddYears(-18);
            _kayitTarihi.Value = DateTime.Today;
            _sinif.SelectedIndex = siniflar.FindIndex(s => s.Kod == "B");
            SecimYap(_durum, KursiyerDurumu.Aktif);
            return;
        }

        Kursiyer k = servisler.Kursiyer.DetayliGetir(id);
        _tcNo.Text = k.TcNo;
        _ad.Text = k.Ad;
        _soyad.Text = k.Soyad;
        _telefon.Text = Metinler.Telefon(k.Telefon);
        _email.Text = k.Email ?? "";
        _dogumTarihi.Value = k.DogumTarihi;
        _kayitTarihi.Value = k.KayitTarihi;
        SecimYap(_sinif, k.EhliyetSinifiId);
        SecimYap(_durum, k.Durum);

        AltBaslikYaz($"{k.AdSoyad}   ·   Yaş: {k.Yas}   ·   Direksiyon: {k.TamamlananDireksiyonSaati:0.#} / " +
                     $"{k.EhliyetSinifi?.GerekliDireksiyonSaati} saat   ·   Kalan borç: {Metinler.Para(k.KalanBorc)}");
    }

    /// <summary>Formdaki bilgiler kursiyere aktarılır ve iş katmanı üzerinden kaydedilir.</summary>
    protected override void Kaydet()
    {
        using var servisler = new Servisler(_oturum);

        // Düzenlemede kayıt bu bağlamda yeniden okunur; değişiklikler ancak servis onaylarsa yazılır.
        // Alanlar formdaki sırayla aktarılır; ilk hatalı alan ilk uyarıyı verir.
        Kursiyer k = _kursiyerId is int id ? servisler.Kursiyer.Getir(id) : new Kursiyer();
        k.TcNo = _tcNo.Text;
        k.Ad = _ad.Text;
        k.Soyad = _soyad.Text;
        k.Telefon = _telefon.Text;
        k.Email = _email.Text;
        k.DogumTarihi = _dogumTarihi.Value;
        k.KayitTarihi = _kayitTarihi.Value.Date;
        k.EhliyetSinifiId = SeciliDeger<int>(_sinif, "Ehliyet sınıfı");
        k.Durum = SeciliDeger<KursiyerDurumu>(_durum, "Durum");

        servisler.Kursiyer.EkleVeyaGuncelle(k);

        KaydedilenId = k.Id;
    }
}
