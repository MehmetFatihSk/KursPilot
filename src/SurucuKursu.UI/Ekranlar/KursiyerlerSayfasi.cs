using System.ComponentModel;
using SurucuKursu.Business;
using SurucuKursu.Business.Common;
using SurucuKursu.Entities.Entities;
using SurucuKursu.Entities.Enums;
using SurucuKursu.UI.Ortak;

namespace SurucuKursu.UI.Ekranlar;

/// <summary>Tabloda bir kursiyer satırı. Sütun başlıkları DisplayName'den gelir.</summary>
public sealed class KursiyerSatiri
{
    [Browsable(false)] public int Id { get; init; }
    [Browsable(false)] public KursiyerDurumu DurumDegeri { get; init; }
    [Browsable(false)] public bool BorcVar { get; init; }

    [DisplayName("T.C. Kimlik No")] public string TcNo { get; init; } = "";
    [DisplayName("Ad Soyad")] public string AdSoyad { get; init; } = "";
    [DisplayName("Telefon")] public string Telefon { get; init; } = "";
    [DisplayName("Sınıf")] public string Sinif { get; init; } = "";
    [DisplayName("Durum")] public string Durum { get; init; } = "";
    [DisplayName("Kayıt Tarihi")] public DateTime KayitTarihi { get; init; }
    [DisplayName("Direksiyon (saat)")] public string Direksiyon { get; init; } = "";
    [DisplayName("Kalan Borç")] public string KalanBorc { get; init; } = "";

    public static KursiyerSatiri Olustur(Kursiyer k) => new()
    {
        Id = k.Id,
        DurumDegeri = k.Durum,
        BorcVar = k.KalanBorc > 0,
        TcNo = k.TcNo,
        AdSoyad = k.AdSoyad,
        Telefon = Metinler.Telefon(k.Telefon),
        Sinif = k.EhliyetSinifi?.Kod ?? "",
        Durum = Metinler.Durum(k.Durum),
        KayitTarihi = k.KayitTarihi,
        Direksiyon = $"{k.TamamlananDireksiyonSaati:0.#} / {k.EhliyetSinifi?.GerekliDireksiyonSaati}",
        KalanBorc = Metinler.Para(k.KalanBorc)
    };
}

/// <summary>
/// Kursiyer listesi. Yönetici ve sekreter ekler/düzenler; eğitmen yalnızca görüntüler
/// (düğmeler yetkiye göre eklenir, servis de ayrıca kontrol eder).
/// </summary>
public class KursiyerlerSayfasi : ListeSayfasi<KursiyerSatiri>
{
    private readonly CheckBox _ayrilanlar;
    private readonly bool _yonetebilir;

    /// <summary>Kursiyer listesi kurulur; ekleme, silme ve "Ayrıldı" düğmeleri yalnızca yetkili rollere gösterilir.</summary>
    public KursiyerlerSayfasi(Oturum oturum) : base(oturum)
    {
        _yonetebilir = oturum.YetkisiVar(Yetki.KursiyerYonet);

        _ayrilanlar = new CheckBox { Text = "Ayrılanları göster", AutoSize = true };
        _ayrilanlar.CheckedChanged += (_, _) => Yenile();
        AracEkle(_ayrilanlar);

        StandartDugmeler(_yonetebilir, "Yeni Kursiyer", YeniKursiyer, Sil);
        if (_yonetebilir)
            DugmeEkle("Ayrıldı İşaretle", AyrildiIsaretle, secimGerekli: true);
    }

    protected override string KayitAdi => "kursiyer";

    /// <summary>Kursiyerler arama metnine göre listelenir; ayrılanlar yalnızca istenirse gösterilir.</summary>
    protected override List<KursiyerSatiri> SatirlariGetir(Servisler servisler, string arama) =>
        servisler.Kursiyer.Ara(arama)
            .Where(k => _ayrilanlar.Checked || k.Durum != KursiyerDurumu.Ayrildi)
            .Select(KursiyerSatiri.Olustur)
            .ToList();

    /// <summary>İki satırın aynı kursiyere ait olup olmadığını Id ile karşılaştırır.</summary>
    protected override bool AyniKayit(KursiyerSatiri a, KursiyerSatiri b) => a.Id == b.Id;

    /// <summary>Satıra çift tıklanınca kursiyer penceresi açılır.</summary>
    protected override void SatirAc(KursiyerSatiri satir) => Ac(satir);

    /// <summary>Tablo sütunlarının genişlikleri ve biçimleri ayarlanır.</summary>
    protected override void SutunlariDuzenle(DataGridView tablo)
    {
        tablo.Columns[nameof(KursiyerSatiri.KayitTarihi)]!.DefaultCellStyle.Format = "dd.MM.yyyy";
        tablo.Columns[nameof(KursiyerSatiri.KalanBorc)]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        tablo.Columns[nameof(KursiyerSatiri.Sinif)]!.FillWeight = 45;
        tablo.Columns[nameof(KursiyerSatiri.AdSoyad)]!.DefaultCellStyle.Font = Tema.GovdeKalin;

        foreach (DataGridViewRow satir in tablo.Rows)
        {
            if (satir.DataBoundItem is not KursiyerSatiri k) continue;
            if (k.DurumDegeri == KursiyerDurumu.Ayrildi)
                satir.DefaultCellStyle.ForeColor = Tema.SolukYazi;    // ayrılanlar soluk
            satir.Cells[nameof(KursiyerSatiri.KalanBorc)].Style.ForeColor = k.BorcVar ? Tema.Uyari : Tema.Basari;
        }
    }

    /// <summary>Durum sütununun rozet rengi kursiyerin durumuna göre belirlenir.</summary>
    protected override Color? RozetRengi(string sutunAdi, KursiyerSatiri satir) =>
        sutunAdi != nameof(KursiyerSatiri.Durum) ? null : satir.DurumDegeri switch
        {
            KursiyerDurumu.Aktif => Tema.Basari,
            KursiyerDurumu.SinavAsamasinda => Tema.Birincil,
            KursiyerDurumu.Mezun => Tema.Mor,
            _ => Tema.Gri
        };

    /// <summary>Yeni kursiyer penceresini açar.</summary>
    private void YeniKursiyer()
    {
        using var form = new KursiyerForm(Oturum, kursiyerId: null, saltOkunur: false);
        if (form.ShowDialog(this) == DialogResult.OK)
            Yenile(s => s.Id == form.KaydedilenId);
    }

    /// <summary>Kursiyer penceresini açar; yetkisi olmayan yalnızca görüntüler.</summary>
    private void Ac(KursiyerSatiri satir)
    {
        using var form = new KursiyerForm(Oturum, satir.Id, saltOkunur: !_yonetebilir);
        if (form.ShowDialog(this) == DialogResult.OK)
            Yenile();
    }

    /// <summary>Onay alınırsa kursiyer "Ayrıldı" olarak işaretlenir; geçmiş kayıtları korunur.</summary>
    private void AyrildiIsaretle()
    {
        KursiyerSatiri satir = Secili!;
        if (!Mesaj.Onay($"{satir.AdSoyad} 'Ayrıldı' olarak işaretlensin mi?\nKursiyerin geçmiş kayıtları korunur."))
            return;

        using (var servisler = new Servisler(Oturum))
            servisler.Kursiyer.AyrildiOlarakIsaretle(satir.Id);
        Yenile();
    }

    /// <summary>Onay alınırsa kursiyer silinir; geçmiş kaydı varsa iş katmanı izin vermez.</summary>
    private void Sil(KursiyerSatiri satir)
    {
        if (!Mesaj.Onay($"{satir.AdSoyad} kalıcı olarak silinsin mi?"))
            return;

        // Ders, sınav veya ödeme kaydı varsa servis silmeye izin vermez ve nedenini söyler
        using (var servisler = new Servisler(Oturum))
            servisler.Kursiyer.Sil(satir.Id);
        Yenile();
    }
}
