using System.ComponentModel;
using SurucuKursu.Business;
using SurucuKursu.Business.Common;
using SurucuKursu.Entities.Entities;
using SurucuKursu.UI.Ortak;

namespace SurucuKursu.UI.Ekranlar;

/// <summary>Ehliyet sınıfı listesindeki bir satır.</summary>
public sealed class EhliyetSinifiSatiri
{
    [Browsable(false)] public int Id { get; init; }
    [DisplayName("Kod")] public string Kod { get; init; } = "";
    [DisplayName("Açıklama")] public string Aciklama { get; init; } = "";
    [DisplayName("Gerekli Direksiyon (saat)")] public int GerekliSaat { get; init; }
    [DisplayName("Kurs Ücreti")] public string Ucret { get; init; } = "";

    public static EhliyetSinifiSatiri Olustur(EhliyetSinifi s) => new()
    {
        Id = s.Id,
        Kod = s.Kod,
        Aciklama = s.Aciklama ?? "",
        GerekliSaat = s.GerekliDireksiyonSaati,
        Ucret = Metinler.Para(s.Ucret)
    };
}

/// <summary>Ehliyet sınıfları (B, A2, C...). Yalnızca yönetici değiştirebilir; diğer personel görüntüler.</summary>
public class EhliyetSiniflariSayfasi : ListeSayfasi<EhliyetSinifiSatiri>
{
    private readonly bool _yonetebilir;

    /// <summary>Ehliyet sınıfı listesi kurulur; ekleme ve silme yalnızca yetkili rollere açılır.</summary>
    public EhliyetSiniflariSayfasi(Oturum oturum) : base(oturum)
    {
        _yonetebilir = oturum.YetkisiVar(Yetki.TanimYonet);
        StandartDugmeler(_yonetebilir, "Yeni Sınıf", Yeni, Sil);
    }

    protected override string KayitAdi => "ehliyet sınıfı";

    /// <summary>Ehliyet sınıfları arama metnine göre süzülerek listelenir.</summary>
    protected override List<EhliyetSinifiSatiri> SatirlariGetir(Servisler servisler, string arama) =>
        servisler.EhliyetSinifi.Listele()
            .Where(s => arama == "" || Metinler.Icerir(s.Kod, arama) || Metinler.Icerir(s.Aciklama, arama))
            .Select(EhliyetSinifiSatiri.Olustur)
            .ToList();

    /// <summary>İki satırın aynı sınıfa ait olup olmadığını Id ile karşılaştırır.</summary>
    protected override bool AyniKayit(EhliyetSinifiSatiri a, EhliyetSinifiSatiri b) => a.Id == b.Id;

    /// <summary>Tablo sütunlarının genişlikleri ve biçimleri ayarlanır.</summary>
    protected override void SutunlariDuzenle(DataGridView tablo)
    {
        tablo.Columns[nameof(EhliyetSinifiSatiri.Kod)]!.FillWeight = 40;
        tablo.Columns[nameof(EhliyetSinifiSatiri.Kod)]!.DefaultCellStyle.Font = Tema.GovdeKalin;
        tablo.Columns[nameof(EhliyetSinifiSatiri.Ucret)]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
    }

    /// <summary>Satıra çift tıklanınca sınıf penceresi açılır; yetkisi olmayan yalnızca görüntüler.</summary>
    protected override void SatirAc(EhliyetSinifiSatiri satir)
    {
        using var form = new EhliyetSinifiForm(Oturum, satir.Id, saltOkunur: !_yonetebilir);
        if (form.ShowDialog(this) == DialogResult.OK)
            Yenile();
    }

    /// <summary>Yeni ehliyet sınıfı penceresini açar.</summary>
    private void Yeni()
    {
        using var form = new EhliyetSinifiForm(Oturum, null, saltOkunur: false);
        if (form.ShowDialog(this) == DialogResult.OK)
            Yenile(s => s.Id == form.KaydedilenId);
    }

    /// <summary>Onay alınırsa sınıf silinir; kursiyeri veya aracı varsa iş katmanı izin vermez.</summary>
    private void Sil(EhliyetSinifiSatiri satir)
    {
        if (!Mesaj.Onay($"{satir.Kod} sınıfı silinsin mi?"))
            return;
        using (var servisler = new Servisler(Oturum))
            servisler.EhliyetSinifi.Sil(satir.Id);   // kursiyer/araç bağlıysa servis izin vermez
        Yenile();
    }
}

/// <summary>Ehliyet sınıfı kartı.</summary>
public class EhliyetSinifiForm : DiyalogFormu
{
    private readonly Oturum _oturum;
    private readonly int? _id;
    private readonly TextBox _kod;
    private readonly TextBox _aciklama;
    private readonly NumericUpDown _saat;
    private readonly NumericUpDown _ucret;

    /// <summary>Ehliyet sınıfı ekleme, düzenleme veya görüntüleme penceresi.</summary>
    public EhliyetSinifiForm(Oturum oturum, int? id, bool saltOkunur)
        : base(id is null ? "Yeni ehliyet sınıfı" : saltOkunur ? "Ehliyet sınıfı" : "Ehliyet sınıfını düzenle", "Kaydet", simge: Tema.Simgeler.Kitap)
    {
        _oturum = oturum;
        _id = id;

        _kod = AlanEkle("Sınıf kodu:", new TextBox { MaxLength = 5, CharacterCasing = CharacterCasing.Upper });
        _aciklama = AlanEkle("Açıklama:", new TextBox { MaxLength = 100 });
        _saat = AlanEkle("Gerekli direksiyon saati:", SayiKutusu(1, 100));
        _ucret = AlanEkle("Kurs ücreti:", SayiKutusu(0, 1_000_000, ondalik: 2));

        if (id is int mevcut)
        {
            using var servisler = new Servisler(oturum);
            EhliyetSinifi s = servisler.EhliyetSinifi.Getir(mevcut);
            _kod.Text = s.Kod;
            _aciklama.Text = s.Aciklama ?? "";
            _saat.Value = s.GerekliDireksiyonSaati;
            _ucret.Value = s.Ucret;
        }
        if (saltOkunur)
            SaltOkunurYap();
    }

    public int KaydedilenId { get; private set; }

    /// <summary>Formdaki bilgiler sınıfa aktarılır ve iş katmanı üzerinden kaydedilir.</summary>
    protected override void Kaydet()
    {
        using var servisler = new Servisler(_oturum);
        EhliyetSinifi s = _id is int id ? servisler.EhliyetSinifi.Getir(id) : new EhliyetSinifi();
        s.Kod = _kod.Text;
        s.Aciklama = string.IsNullOrWhiteSpace(_aciklama.Text) ? null : _aciklama.Text.Trim();
        s.GerekliDireksiyonSaati = (int)_saat.Value;
        s.Ucret = _ucret.Value;

        servisler.EhliyetSinifi.EkleVeyaGuncelle(s);
        KaydedilenId = s.Id;
    }
}
