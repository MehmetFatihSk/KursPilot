using System.ComponentModel;
using SurucuKursu.Business;
using SurucuKursu.Business.Common;
using SurucuKursu.Entities.Entities;
using SurucuKursu.Entities.Enums;
using SurucuKursu.UI.Ortak;

namespace SurucuKursu.UI.Ekranlar;

/// <summary>Araç listesindeki bir satır: tabloda gösterilecek alanlar.</summary>
public sealed class AracSatiri
{
    [Browsable(false)] public int Id { get; init; }
    [Browsable(false)] public bool AktifMi { get; init; }
    [Browsable(false)] public bool BakimGerekli { get; init; }
    [DisplayName("Plaka")] public string Plaka { get; init; } = "";
    [DisplayName("Araç")] public string MarkaModel { get; init; } = "";
    [DisplayName("Yıl")] public int Yil { get; init; }
    [DisplayName("Vites")] public string Vites { get; init; } = "";
    [DisplayName("Sınıf")] public string Sinif { get; init; } = "";
    [DisplayName("Son Bakım")] public string SonBakim { get; init; } = "";
    [DisplayName("Bakım")] public string Bakim { get; init; } = "";
    [DisplayName("Durum")] public string Durum { get; init; } = "";

    public static AracSatiri Olustur(Arac a) => new()
    {
        Id = a.Id,
        AktifMi = a.Aktif,
        BakimGerekli = a.BakimGerekli,
        Plaka = a.Plaka,
        MarkaModel = $"{a.Marka} {a.Model}",
        Yil = a.Yil,
        Vites = Metinler.Vites(a.VitesTipi),
        Sinif = a.EhliyetSinifi?.Kod ?? "",
        SonBakim = a.SonBakimTarihi?.ToString("dd.MM.yyyy") ?? "—",
        Bakim = a.BakimGerekli ? "Bakım gerekli" : "Güncel",
        Durum = Metinler.AktifMi(a.Aktif)
    };
}

/// <summary>
/// Araç listesi. Son bakımı 6 aydan eski olan araçlar turuncu ile vurgulanır.
/// Derslerde/sınavlarda kullanılmış araç silinmez, "Pasif" yapılır.
/// </summary>
public class AraclarSayfasi : ListeSayfasi<AracSatiri>
{
    private readonly bool _yonetebilir;
    private readonly CheckBox _pasifler;
    private readonly CheckBox _bakimGelenler;

    /// <summary>Araç listesi kurulur; ekleme, silme ve aktiflik düğmeleri yalnızca yetkili rollere gösterilir.</summary>
    public AraclarSayfasi(Oturum oturum) : base(oturum)
    {
        _yonetebilir = oturum.YetkisiVar(Yetki.TanimYonet);

        _bakimGelenler = new CheckBox { Text = "Bakımı gelenler", AutoSize = true };
        _bakimGelenler.CheckedChanged += (_, _) => Yenile();
        AracEkle(_bakimGelenler);

        _pasifler = new CheckBox { Text = "Pasifleri göster", AutoSize = true };
        _pasifler.CheckedChanged += (_, _) => Yenile();
        AracEkle(_pasifler);

        StandartDugmeler(_yonetebilir, "Yeni Araç", Yeni, Sil);
        if (_yonetebilir)
            DugmeEkle("Aktif / Pasif", AktiflikDegistir, secimGerekli: true);
    }

    protected override string KayitAdi => "araç";

    /// <summary>Araçlar (veya yalnızca bakımı gelenler) arama metnine göre süzülerek listelenir.</summary>
    protected override List<AracSatiri> SatirlariGetir(Servisler servisler, string arama)
    {
        // "Bakımı gelenler" listesi servisin kendi kuralını kullanır (yalnızca aktif araçlar)
        List<Arac> araclar = _bakimGelenler.Checked ? servisler.Arac.BakimiGelenAraclar() : servisler.Arac.Listele();

        return araclar
            .Where(a => _pasifler.Checked || a.Aktif)
            .Where(a => arama == "" || Metinler.Icerir(a.Plaka, arama.Replace(" ", "")) ||
                        Metinler.Icerir(a.Marka, arama) || Metinler.Icerir(a.Model, arama))
            .Select(AracSatiri.Olustur)
            .ToList();
    }

    /// <summary>İki satırın aynı araca ait olup olmadığını Id ile karşılaştırır (yenilemeden sonra seçimi korumak için).</summary>
    protected override bool AyniKayit(AracSatiri a, AracSatiri b) => a.Id == b.Id;

    /// <summary>Tablo sütunlarının genişlikleri ve biçimleri ayarlanır.</summary>
    protected override void SutunlariDuzenle(DataGridView tablo)
    {
        tablo.Columns[nameof(AracSatiri.Yil)]!.FillWeight = 50;
        tablo.Columns[nameof(AracSatiri.Sinif)]!.FillWeight = 50;
        tablo.Columns[nameof(AracSatiri.Plaka)]!.DefaultCellStyle.Font = Tema.GovdeKalin;
        foreach (DataGridViewRow satir in tablo.Rows)
            if (satir.DataBoundItem is AracSatiri { AktifMi: false })
                satir.DefaultCellStyle.ForeColor = Tema.SolukYazi;
    }

    /// <summary>Bakım ve durum sütunlarının rozet renkleri belirlenir.</summary>
    protected override Color? RozetRengi(string sutunAdi, AracSatiri satir) => sutunAdi switch
    {
        nameof(AracSatiri.Bakim) => satir.BakimGerekli ? Tema.Uyari : Tema.Basari,
        nameof(AracSatiri.Durum) => satir.AktifMi ? Tema.Basari : Tema.Gri,
        _ => null
    };

    /// <summary>Satıra çift tıklanınca araç penceresi açılır; yetkisi olmayan yalnızca görüntüler.</summary>
    protected override void SatirAc(AracSatiri satir)
    {
        using var form = new AracForm(Oturum, satir.Id, saltOkunur: !_yonetebilir);
        if (form.ShowDialog(this) == DialogResult.OK)
            Yenile();
    }

    /// <summary>Yeni araç penceresini açar.</summary>
    private void Yeni()
    {
        using var form = new AracForm(Oturum, null, saltOkunur: false);
        if (form.ShowDialog(this) == DialogResult.OK)
            Yenile(s => s.Id == form.KaydedilenId);
    }

    /// <summary>Onay alınırsa seçili araç aktif veya pasif yapılır.</summary>
    private void AktiflikDegistir()
    {
        AracSatiri satir = Secili!;
        if (!Mesaj.Onay($"{satir.Plaka} '{(satir.AktifMi ? "Pasif" : "Aktif")}' yapılsın mı?"))
            return;

        using (var servisler = new Servisler(Oturum))
        {
            Arac a = servisler.Arac.Getir(satir.Id);
            a.Aktif = !a.Aktif;
            servisler.Arac.Guncelle(a);
        }
        Yenile();
    }

    /// <summary>Onay alınırsa araç silinir; derste kullanılmışsa iş katmanı izin vermez.</summary>
    private void Sil(AracSatiri satir)
    {
        if (!Mesaj.Onay($"{satir.Plaka} kalıcı olarak silinsin mi?"))
            return;
        using (var servisler = new Servisler(Oturum))
            servisler.Arac.Sil(satir.Id);   // ders/sınavda kullanıldıysa servis izin vermez
        Yenile();
    }
}

/// <summary>Araç kartı.</summary>
public class AracForm : DiyalogFormu
{
    private readonly Oturum _oturum;
    private readonly int? _id;
    private readonly TextBox _plaka;
    private readonly TextBox _marka;
    private readonly TextBox _model;
    private readonly NumericUpDown _yil;
    private readonly ComboBox _vites;
    private readonly ComboBox _sinif;
    private readonly DateTimePicker _sonBakim;
    private readonly CheckBox _aktif;

    /// <summary>Araç ekleme, düzenleme veya görüntüleme penceresi.</summary>
    public AracForm(Oturum oturum, int? id, bool saltOkunur)
        : base(id is null ? "Yeni araç" : saltOkunur ? "Araç bilgileri" : "Aracı düzenle", "Kaydet", sutunSayisi: 2, simge: Tema.Simgeler.Araba)
    {
        _oturum = oturum;
        _id = id;

        _plaka = AlanEkle("Plaka:", new TextBox { MaxLength = 15, CharacterCasing = CharacterCasing.Upper, PlaceholderText = "34ABC123" });
        _marka = AlanEkle("Marka:", new TextBox { MaxLength = 30 });
        _model = AlanEkle("Model:", new TextBox { MaxLength = 30 });
        _yil = AlanEkle("Model yılı:", SayiKutusu(1990, DateTime.Today.Year + 1));
        _vites = AlanEkle("Vites:", SecimKutusu());
        _sinif = AlanEkle("Ehliyet sınıfı:", SecimKutusu());
        // Kutucuk işaretli değilse "bakım bilgisi yok" demektir
        _sonBakim = AlanEkle("Son bakım tarihi:", new DateTimePicker { Format = DateTimePickerFormat.Short, ShowCheckBox = true });
        _aktif = AlanEkle("Durum:", new CheckBox { Text = "Aktif", Checked = true });

        _yil.ThousandsSeparator = false;
        _vites.Items.AddRange(Metinler.VitesSecenekleri());

        using var servisler = new Servisler(oturum);
        _sinif.Items.AddRange(servisler.EhliyetSinifi.Listele()
            .Select(s => new Metinler.Secenek<int>($"{s.Kod} – {s.Aciklama}", s.Id)).ToArray());

        if (id is int mevcut)
        {
            Arac a = servisler.Arac.Getir(mevcut);
            _plaka.Text = a.Plaka;
            _marka.Text = a.Marka;
            _model.Text = a.Model;
            _yil.Value = a.Yil;
            SecimYap(_vites, a.VitesTipi);
            SecimYap(_sinif, a.EhliyetSinifiId);
            _sonBakim.Checked = a.SonBakimTarihi is not null;
            if (a.SonBakimTarihi is DateTime bakim) _sonBakim.Value = bakim;
            _aktif.Checked = a.Aktif;
        }
        else
        {
            _yil.Value = DateTime.Today.Year;
            SecimYap(_vites, VitesTipi.Manuel);
            _sonBakim.Value = DateTime.Today;
        }

        if (saltOkunur)
            SaltOkunurYap();
    }

    public int KaydedilenId { get; private set; }

    /// <summary>Formdaki bilgiler araca aktarılır ve iş katmanı üzerinden kaydedilir.</summary>
    protected override void Kaydet()
    {
        // Alanlar formdaki sırayla aktarılır; ilk hatalı alan ilk uyarıyı verir
        using var servisler = new Servisler(_oturum);
        Arac a = _id is int id ? servisler.Arac.Getir(id) : new Arac();
        a.Plaka = _plaka.Text;
        a.Marka = _marka.Text;
        a.Model = _model.Text;
        a.Yil = (int)_yil.Value;
        a.VitesTipi = SeciliDeger<VitesTipi>(_vites, "Vites");
        a.EhliyetSinifiId = SeciliDeger<int>(_sinif, "Ehliyet sınıfı");
        a.SonBakimTarihi = _sonBakim.Checked ? _sonBakim.Value.Date : null;
        a.Aktif = _aktif.Checked;

        servisler.Arac.EkleVeyaGuncelle(a);
        KaydedilenId = a.Id;
    }
}
