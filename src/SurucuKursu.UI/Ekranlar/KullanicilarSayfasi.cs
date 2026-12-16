using System.ComponentModel;
using System.Text;
using SurucuKursu.Business;
using SurucuKursu.Business.Common;
using SurucuKursu.Business.Services;
using SurucuKursu.Entities.Entities;
using SurucuKursu.Entities.Enums;
using SurucuKursu.UI.Ortak;

namespace SurucuKursu.UI.Ekranlar;

/// <summary>Kullanıcı listesindeki bir satır: kullanıcı adı, rol, kişi, e-posta ve durum.</summary>
public sealed class KullaniciSatiri
{
    [Browsable(false)] public int Id { get; init; }
    [Browsable(false)] public KullaniciRolu RolDegeri { get; init; }
    [Browsable(false)] public bool AktifMi { get; init; }
    [Browsable(false)] public int EpostaDurumu { get; init; }   // 0 yok, 1 bekliyor, 2 doğrulandı

    [DisplayName("Kullanıcı Adı")] public string KullaniciAdi { get; init; } = "";
    [DisplayName("Ad Soyad")] public string AdSoyad { get; init; } = "";
    [DisplayName("Rol")] public string Rol { get; init; } = "";
    [DisplayName("E-posta")] public string Email { get; init; } = "";
    [DisplayName("E-posta Durumu")] public string EpostaDurumMetni { get; init; } = "";
    [DisplayName("Hesap")] public string Durum { get; init; } = "";

    /// <summary>Kullanıcı kaydından tablo satırı oluşturur; e-postanın doğrulanıp doğrulanmadığı da gösterilir.</summary>
    public static KullaniciSatiri Olustur(Kullanici k)
    {
        int eposta = string.IsNullOrEmpty(k.Email) ? 0 : k.EmailDogrulandi ? 2 : 1;
        return new KullaniciSatiri
        {
            Id = k.Id,
            RolDegeri = k.Rol,
            AktifMi = k.Aktif,
            EpostaDurumu = eposta,
            KullaniciAdi = k.KullaniciAdi,
            AdSoyad = k.Kursiyer?.AdSoyad ?? k.Egitmen?.AdSoyad ?? "—",
            Rol = Oturum.RolGorunenAdi(k.Rol),
            Email = k.Email ?? "",
            EpostaDurumMetni = eposta switch { 2 => "Doğrulandı", 1 => "Doğrulanmadı", _ => "E-posta yok" },
            Durum = Metinler.AktifMi(k.Aktif)
        };
    }
}

/// <summary>
/// Kullanıcı hesapları (yalnızca yönetici). Personel ve eğitmen hesapları buradan açılır;
/// kursiyer hesapları kursiyer kartından da açılabilir. Hesap açılınca kullanıcıya e-postayla
/// şifre belirleme kodu gider.
/// </summary>
public class KullanicilarSayfasi : ListeSayfasi<KullaniciSatiri>
{
    /// <summary>Kullanıcı listesi kurulur: hesap açma, kod gönderme, aktiflik ve silme düğmeleri.</summary>
    public KullanicilarSayfasi(Oturum oturum) : base(oturum)
    {
        DugmeEkle("+  Personel Hesabı", YeniPersonel, tur: DugmeTuru.Birincil);
        DugmeEkle("Eğitmen Hesabı", YeniEgitmen);
        DugmeEkle("Kod Gönder", KodGonder, secimGerekli: true);
        DugmeEkle("Aktif / Pasif", AktiflikDegistir, secimGerekli: true);
        DugmeEkle("Sil", Sil, secimGerekli: true, tur: DugmeTuru.Tehlike);
    }

    protected override string KayitAdi => "hesap";

    /// <summary>Kullanıcılar arama metnine göre süzülerek listelenir.</summary>
    protected override List<KullaniciSatiri> SatirlariGetir(Servisler servisler, string arama) =>
        servisler.Kullanici.Listele()
            .Select(KullaniciSatiri.Olustur)
            .Where(s => arama == "" || Metinler.Icerir(s.KullaniciAdi, arama) || Metinler.Icerir(s.AdSoyad, arama) ||
                        Metinler.Icerir(s.Email, arama))
            .ToList();

    /// <summary>İki satırın aynı kullanıcıya ait olup olmadığını Id ile karşılaştırır.</summary>
    protected override bool AyniKayit(KullaniciSatiri a, KullaniciSatiri b) => a.Id == b.Id;

    /// <summary>Tablo sütunlarının genişlikleri ve biçimleri ayarlanır.</summary>
    protected override void SutunlariDuzenle(DataGridView tablo)
    {
        tablo.Columns[nameof(KullaniciSatiri.KullaniciAdi)]!.DefaultCellStyle.Font = Tema.GovdeKalin;
        tablo.Columns[nameof(KullaniciSatiri.Email)]!.FillWeight = 140;
        foreach (DataGridViewRow satir in tablo.Rows)
            if (satir.DataBoundItem is KullaniciSatiri { AktifMi: false })
                satir.DefaultCellStyle.ForeColor = Tema.SolukYazi;
    }

    /// <summary>Rol, e-posta ve durum sütunlarının rozet renkleri belirlenir.</summary>
    protected override Color? RozetRengi(string sutunAdi, KullaniciSatiri satir) => sutunAdi switch
    {
        nameof(KullaniciSatiri.Rol) => satir.RolDegeri switch
        {
            KullaniciRolu.Yonetici => Tema.Tehlike,
            KullaniciRolu.Sekreter => Tema.Mor,
            KullaniciRolu.Egitmen => Tema.Birincil,
            _ => Tema.Basari
        },
        nameof(KullaniciSatiri.EpostaDurumMetni) => satir.EpostaDurumu switch { 2 => Tema.Basari, 1 => Tema.Uyari, _ => Tema.Gri },
        nameof(KullaniciSatiri.Durum) => satir.AktifMi ? Tema.Basari : Tema.Gri,
        _ => null
    };

    /// <summary>Yönetici veya sekreter hesabı açma penceresini açar.</summary>
    private void YeniPersonel()
    {
        using var form = new PersonelHesabiForm(Oturum);
        HesapFormuSonucu(form, form.ShowDialog(this), () => form.Sonuc, form.KullaniciAdi);
    }

    /// <summary>Eğitmen hesabı açma penceresini açar.</summary>
    private void YeniEgitmen()
    {
        using var form = new EgitmenHesabiForm(Oturum);
        HesapFormuSonucu(form, form.ShowDialog(this), () => form.Sonuc, form.KullaniciAdi);
    }

    /// <summary>Hesap açıldıysa liste yenilenir ve kodun gönderildiği bildirilir.</summary>
    private void HesapFormuSonucu(Form form, DialogResult sonuc, Func<KodGonderimSonucu?> gonderim, string kullaniciAdi)
    {
        if (sonuc != DialogResult.OK || gonderim() is not { } g)
            return;
        Yenile(s => s.KullaniciAdi == kullaniciAdi.Trim().ToLowerInvariant());
        Bildirim.KodGonderildi(g, $"'{kullaniciAdi}' hesabı açıldı.");
    }

    /// <summary>Seçili kullanıcıya yeni bir doğrulama kodu gönderilir.</summary>
    private void KodGonder()
    {
        KullaniciSatiri satir = Secili!;
        if (satir.Email == "")
            throw new IsKuraliException("Bu hesabın e-posta adresi yok. Kursiyer hesabıysa kursiyer kartındaki 'Giriş Hesabı' ile adres girin.");
        if (!Mesaj.Onay($"{satir.Email} adresine {(satir.EpostaDurumu == 2 ? "şifre sıfırlama" : "şifre belirleme")} kodu gönderilsin mi?"))
            return;

        KodGonderimSonucu gonderim;
        using (var servisler = new Servisler(Oturum))
            gonderim = servisler.Kullanici.KodGonder(satir.Id);
        Yenile();
        Bildirim.KodGonderildi(gonderim);
    }

    /// <summary>Onay alınırsa seçili hesap aktif veya pasif yapılır.</summary>
    private void AktiflikDegistir()
    {
        KullaniciSatiri satir = Secili!;
        if (!Mesaj.Onay($"'{satir.KullaniciAdi}' hesabı {(satir.AktifMi ? "pasif" : "aktif")} yapılsın mı?"))
            return;
        using (var servisler = new Servisler(Oturum))
            servisler.Kullanici.AktiflikDegistir(satir.Id, !satir.AktifMi);
        Yenile();
    }

    /// <summary>Onay alınırsa hesap silinir; kişinin kursiyer veya eğitmen kaydı silinmez.</summary>
    private void Sil()
    {
        KullaniciSatiri satir = Secili!;
        if (!Mesaj.Onay($"'{satir.KullaniciAdi}' hesabı kalıcı olarak silinsin mi?\n(Kişinin kursiyer/eğitmen kaydı silinmez.)"))
            return;
        using (var servisler = new Servisler(Oturum))
            servisler.Kullanici.Sil(satir.Id);   // kendi hesabını ve son yöneticiyi servis korur
        Yenile();
    }
}

/// <summary>Yönetici veya sekreter hesabı açma.</summary>
public class PersonelHesabiForm : DiyalogFormu
{
    private readonly Oturum _oturum;
    private readonly TextBox _kullaniciAdi;
    private readonly TextBox _email;
    private readonly ComboBox _rol;

    /// <summary>Yönetici veya sekreter hesabı açma penceresi: kullanıcı adı, e-posta ve rol.</summary>
    public PersonelHesabiForm(Oturum oturum) : base("Personel hesabı aç", "Hesabı Aç ve Kod Gönder", simge: Tema.Simgeler.Yonetici)
    {
        _oturum = oturum;
        AltBaslikYaz("Yönetici veya sekreter hesabı. Kişinin e-postasına şifresini kendisinin belirleyeceği bir kod gönderilir.");
        _kullaniciAdi = AlanEkle("Kullanıcı adı", new TextBox { MaxLength = 30 });
        _email = AlanEkle("E-posta", new TextBox { MaxLength = 100 });
        _rol = AlanEkle("Rol", SecimKutusu());
        _rol.Items.Add(new Metinler.Secenek<KullaniciRolu>("Sekreter", KullaniciRolu.Sekreter));
        _rol.Items.Add(new Metinler.Secenek<KullaniciRolu>("Yönetici", KullaniciRolu.Yonetici));
        _rol.SelectedIndex = 0;
    }

    public string KullaniciAdi => _kullaniciAdi.Text;
    public KodGonderimSonucu? Sonuc { get; private set; }

    /// <summary>Hesap açılır ve kişinin e-postasına şifre belirleme kodu gönderilir.</summary>
    protected override void Kaydet()
    {
        using var servisler = new Servisler(_oturum);
        Sonuc = servisler.Kullanici.PersonelHesabiOlustur(_kullaniciAdi.Text, _email.Text, SeciliDeger<KullaniciRolu>(_rol, "Rol"));
    }
}

/// <summary>Bir eğitmen kaydına bağlı hesap açma. Listede yalnızca hesabı olmayan aktif eğitmenler çıkar.</summary>
public class EgitmenHesabiForm : DiyalogFormu
{
    private readonly Oturum _oturum;
    private readonly ComboBox _egitmen;
    private readonly TextBox _kullaniciAdi;
    private readonly TextBox _email;
    private readonly Dictionary<int, Egitmen> _egitmenler;

    /// <summary>Kayıtlı bir eğitmen için giriş hesabı açma penceresi.</summary>
    public EgitmenHesabiForm(Oturum oturum) : base("Eğitmen hesabı aç", "Hesabı Aç ve Kod Gönder", simge: Tema.Simgeler.Kisi)
    {
        _oturum = oturum;
        AltBaslikYaz("Eğitmen kendi derslerini görür ve derslerini değerlendirir.\nE-postasına şifre belirleme kodu gönderilir.");
        _egitmen = AlanEkle("Eğitmen", SecimKutusu());
        _kullaniciAdi = AlanEkle("Kullanıcı adı", new TextBox { MaxLength = 30 });
        _email = AlanEkle("E-posta", new TextBox { MaxLength = 100 });

        using var servisler = new Servisler(oturum);
        HashSet<int> hesabiOlanlar = servisler.Kullanici.Listele().Where(k => k.EgitmenId is not null)
                                              .Select(k => k.EgitmenId!.Value).ToHashSet();
        _egitmenler = servisler.Egitmen.AktifEgitmenler().Where(e => !hesabiOlanlar.Contains(e.Id)).ToDictionary(e => e.Id);
        _egitmen.Items.AddRange(_egitmenler.Values.Select(e => new Metinler.Secenek<int>(e.AdSoyad, e.Id)).ToArray());

        // Eğitmen seçilince kullanıcı adı ve e-posta önerilir
        _egitmen.SelectedIndexChanged += (_, _) =>
        {
            if (_egitmen.SelectedItem is not Metinler.Secenek<int> s) return;
            Egitmen e = _egitmenler[s.Deger];
            _kullaniciAdi.Text = KullaniciAdiOner(e);
            _email.Text = e.Email ?? "";
        };
        if (_egitmen.Items.Count > 0)
            _egitmen.SelectedIndex = 0;
        else
            AltBaslikYaz("Hesabı olmayan aktif eğitmen yok.");
    }

    public string KullaniciAdi => _kullaniciAdi.Text;
    public KodGonderimSonucu? Sonuc { get; private set; }

    /// <summary>Seçilen eğitmen için hesap açılır ve e-postasına şifre belirleme kodu gönderilir.</summary>
    protected override void Kaydet()
    {
        int egitmenId = SeciliDeger<int>(_egitmen, "Eğitmen");
        using var servisler = new Servisler(_oturum);
        Sonuc = servisler.Kullanici.EgitmenHesabiOlustur(egitmenId, _kullaniciAdi.Text, _email.Text);
    }

    /// <summary>Ad ve soyaddan kullanıcı adı önerir: "Ahmet YILMAZ" için "ahmet.yilmaz" (Türkçe harfler sadeleştirilir).</summary>
    private static string KullaniciAdiOner(Egitmen e)
    {
        var sb = new StringBuilder();
        foreach (char c in $"{e.Ad}.{e.Soyad}".ToLower(new System.Globalization.CultureInfo("tr-TR")))
            sb.Append(c switch { 'ı' => 'i', 'ğ' => 'g', 'ü' => 'u', 'ş' => 's', 'ö' => 'o', 'ç' => 'c', ' ' => '.', _ => c });
        return sb.ToString();
    }
}
