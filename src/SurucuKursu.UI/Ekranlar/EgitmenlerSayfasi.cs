using System.ComponentModel;
using SurucuKursu.Business;
using SurucuKursu.Business.Common;
using SurucuKursu.Entities.Entities;
using SurucuKursu.UI.Ortak;

namespace SurucuKursu.UI.Ekranlar;

/// <summary>Eğitmen listesindeki bir satır: tabloda gösterilecek alanlar.</summary>
public sealed class EgitmenSatiri
{
    [Browsable(false)] public int Id { get; init; }
    [Browsable(false)] public bool AktifMi { get; init; }
    [DisplayName("T.C. Kimlik No")] public string TcNo { get; init; } = "";
    [DisplayName("Ad Soyad")] public string AdSoyad { get; init; } = "";
    [DisplayName("Telefon")] public string Telefon { get; init; } = "";
    [DisplayName("E-posta")] public string Email { get; init; } = "";
    [DisplayName("İşe Başlama")] public DateTime IseBaslama { get; init; }
    [DisplayName("Durum")] public string Durum { get; init; } = "";

    public static EgitmenSatiri Olustur(Egitmen e) => new()
    {
        Id = e.Id,
        AktifMi = e.Aktif,
        TcNo = e.TcNo,
        AdSoyad = e.AdSoyad,
        Telefon = Metinler.Telefon(e.Telefon),
        Email = e.Email ?? "",
        IseBaslama = e.IseBaslamaTarihi,
        Durum = Metinler.AktifMi(e.Aktif)
    };
}

/// <summary>Eğitmen listesi. Ders geçmişi olan eğitmen silinmez, "Pasif" yapılır.</summary>
public class EgitmenlerSayfasi : ListeSayfasi<EgitmenSatiri>
{
    private readonly bool _yonetebilir;
    private readonly CheckBox _pasifler;

    /// <summary>Eğitmen listesi kurulur; ekleme, silme ve aktiflik düğmeleri yalnızca yetkili rollere gösterilir.</summary>
    public EgitmenlerSayfasi(Oturum oturum) : base(oturum)
    {
        _yonetebilir = oturum.YetkisiVar(Yetki.TanimYonet);

        _pasifler = new CheckBox { Text = "Pasifleri göster", AutoSize = true };
        _pasifler.CheckedChanged += (_, _) => Yenile();
        AracEkle(_pasifler);

        StandartDugmeler(_yonetebilir, "Yeni Eğitmen", Yeni, Sil);
        if (_yonetebilir)
            DugmeEkle("Aktif / Pasif", AktiflikDegistir, secimGerekli: true);
    }

    protected override string KayitAdi => "eğitmen";

    /// <summary>Eğitmenler arama metnine göre süzülür; pasif eğitmenler yalnızca istenirse gösterilir.</summary>
    protected override List<EgitmenSatiri> SatirlariGetir(Servisler servisler, string arama) =>
        servisler.Egitmen.Listele()
            .Where(e => _pasifler.Checked || e.Aktif)
            .Where(e => arama == "" || Metinler.Icerir(e.AdSoyad, arama) || e.TcNo.Contains(arama) || e.Telefon.Contains(arama))
            .Select(EgitmenSatiri.Olustur)
            .ToList();

    /// <summary>İki satırın aynı eğitmene ait olup olmadığını Id ile karşılaştırır.</summary>
    protected override bool AyniKayit(EgitmenSatiri a, EgitmenSatiri b) => a.Id == b.Id;

    /// <summary>Tablo sütunlarının genişlikleri ve biçimleri ayarlanır.</summary>
    protected override void SutunlariDuzenle(DataGridView tablo)
    {
        tablo.Columns[nameof(EgitmenSatiri.IseBaslama)]!.DefaultCellStyle.Format = "dd.MM.yyyy";
        tablo.Columns[nameof(EgitmenSatiri.AdSoyad)]!.DefaultCellStyle.Font = Tema.GovdeKalin;
        foreach (DataGridViewRow satir in tablo.Rows)
            if (satir.DataBoundItem is EgitmenSatiri { AktifMi: false })
                satir.DefaultCellStyle.ForeColor = Tema.SolukYazi;
    }

    /// <summary>Durum sütununun rozet rengi: aktif yeşil, pasif gri.</summary>
    protected override Color? RozetRengi(string sutunAdi, EgitmenSatiri satir) =>
        sutunAdi == nameof(EgitmenSatiri.Durum) ? (satir.AktifMi ? Tema.Basari : Tema.Gri) : null;

    /// <summary>Satıra çift tıklanınca eğitmen penceresi açılır; yetkisi olmayan yalnızca görüntüler.</summary>
    protected override void SatirAc(EgitmenSatiri satir)
    {
        using var form = new EgitmenForm(Oturum, satir.Id, saltOkunur: !_yonetebilir);
        if (form.ShowDialog(this) == DialogResult.OK)
            Yenile();
    }

    /// <summary>Yeni eğitmen penceresini açar.</summary>
    private void Yeni()
    {
        using var form = new EgitmenForm(Oturum, null, saltOkunur: false);
        if (form.ShowDialog(this) == DialogResult.OK)
            Yenile(s => s.Id == form.KaydedilenId);
    }

    /// <summary>Onay alınırsa seçili eğitmen aktif veya pasif yapılır.</summary>
    private void AktiflikDegistir()
    {
        EgitmenSatiri satir = Secili!;
        string yeni = satir.AktifMi ? "Pasif" : "Aktif";
        if (!Mesaj.Onay($"{satir.AdSoyad} '{yeni}' yapılsın mı?" +
                        (satir.AktifMi ? "\nPasif eğitmene yeni ders planlanamaz ve hesabıyla giriş yapamaz." : "")))
            return;

        using (var servisler = new Servisler(Oturum))
        {
            Egitmen e = servisler.Egitmen.Getir(satir.Id);
            e.Aktif = !e.Aktif;
            servisler.Egitmen.Guncelle(e);
        }
        Yenile();
    }

    /// <summary>Onay alınırsa eğitmen silinir; dersi varsa iş katmanı izin vermez.</summary>
    private void Sil(EgitmenSatiri satir)
    {
        if (!Mesaj.Onay($"{satir.AdSoyad} kalıcı olarak silinsin mi?"))
            return;
        using (var servisler = new Servisler(Oturum))
            servisler.Egitmen.Sil(satir.Id);   // dersi veya hesabı varsa servis izin vermez
        Yenile();
    }
}

/// <summary>Eğitmen kartı.</summary>
public class EgitmenForm : DiyalogFormu
{
    private readonly Oturum _oturum;
    private readonly int? _id;
    private readonly TextBox _tcNo;
    private readonly TextBox _ad;
    private readonly TextBox _soyad;
    private readonly TextBox _telefon;
    private readonly TextBox _email;
    private readonly DateTimePicker _iseBaslama;
    private readonly CheckBox _aktif;

    /// <summary>Eğitmen ekleme, düzenleme veya görüntüleme penceresi.</summary>
    public EgitmenForm(Oturum oturum, int? id, bool saltOkunur)
        : base(id is null ? "Yeni eğitmen" : saltOkunur ? "Eğitmen bilgileri" : "Eğitmeni düzenle", "Kaydet", sutunSayisi: 2, simge: Tema.Simgeler.Kisi)
    {
        _oturum = oturum;
        _id = id;

        _tcNo = AlanEkle("T.C. Kimlik No:", new TextBox { MaxLength = 11 });
        _ad = AlanEkle("Ad:", new TextBox { MaxLength = 50 });
        _soyad = AlanEkle("Soyad:", new TextBox { MaxLength = 50 });
        _telefon = AlanEkle("Telefon:", new TextBox { MaxLength = 15, PlaceholderText = "05XX XXX XX XX" });
        _email = AlanEkle("E-posta:", new TextBox { MaxLength = 100, PlaceholderText = "(isteğe bağlı)" });
        _iseBaslama = AlanEkle("İşe başlama tarihi:", TarihSecici());
        _aktif = AlanEkle("Durum:", new CheckBox { Text = "Aktif", Checked = true });

        if (id is int mevcut)
        {
            using var servisler = new Servisler(oturum);
            Egitmen e = servisler.Egitmen.Getir(mevcut);
            _tcNo.Text = e.TcNo;
            _ad.Text = e.Ad;
            _soyad.Text = e.Soyad;
            _telefon.Text = Metinler.Telefon(e.Telefon);
            _email.Text = e.Email ?? "";
            _iseBaslama.Value = e.IseBaslamaTarihi;
            _aktif.Checked = e.Aktif;
        }
        if (saltOkunur)
            SaltOkunurYap();
    }

    public int KaydedilenId { get; private set; }

    /// <summary>Formdaki bilgiler eğitmene aktarılır ve iş katmanı üzerinden kaydedilir.</summary>
    protected override void Kaydet()
    {
        using var servisler = new Servisler(_oturum);
        Egitmen e = _id is int id ? servisler.Egitmen.Getir(id) : new Egitmen();
        e.TcNo = _tcNo.Text;
        e.Ad = _ad.Text;
        e.Soyad = _soyad.Text;
        e.Telefon = _telefon.Text;
        e.Email = _email.Text;
        e.IseBaslamaTarihi = _iseBaslama.Value.Date;
        e.Aktif = _aktif.Checked;

        servisler.Egitmen.EkleVeyaGuncelle(e);
        KaydedilenId = e.Id;
    }
}
