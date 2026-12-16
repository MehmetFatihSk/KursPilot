using SurucuKursu.Business;
using SurucuKursu.Business.Common;
using SurucuKursu.Business.Services;
using SurucuKursu.UI.Ortak;

namespace SurucuKursu.UI.Ekranlar;

/// <summary>
/// Dashboard (yönetici ve sekreter): üstte dört özet kutucuğu, altında dört grafik.
/// Veriler IstatistikServisi'nden gelir; ekran her açıldığında güncellenir.
/// </summary>
public class DashboardSayfasi : UserControl
{
    private const int Bosluk = 16;

    private readonly Oturum _oturum;
    private readonly TableLayoutPanel _kutucuklar;
    private readonly SutunGrafigi _tahsilat = new() { EksenBicimi = KisaTutar };
    private readonly YatayCubukGrafigi _durumlar = new();
    private readonly YatayCubukGrafigi _egitmenler = new();
    private readonly YatayCubukGrafigi _sinavlar = new() { UstSinir = 100 };

    /// <summary>Dashboard kurulur: üstte dört özet kutucuğu, altında dört grafik kartı.</summary>
    public DashboardSayfasi(Oturum oturum)
    {
        _oturum = oturum;
        BackColor = Tema.Arkaplan;
        // Pencere bu boyuttan küçükse grafikler sıkışmaz, sayfa kaydırılır
        AutoScroll = true;
        AutoScrollMinSize = new Size(1000, 720);

        _kutucuklar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, Margin = new Padding(0, 0, 0, Bosluk) };
        for (int i = 0; i < 4; i++)
            _kutucuklar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));

        var duzen = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3 };
        duzen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        duzen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        duzen.RowStyles.Add(new RowStyle(SizeType.Absolute, 124 + Bosluk));
        duzen.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        duzen.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        duzen.Controls.Add(_kutucuklar, 0, 0);
        duzen.SetColumnSpan(_kutucuklar, 2);
        duzen.Controls.Add(GrafikKarti("Aylık tahsilat", "Son 6 ay, alınan ödemeler", _tahsilat, sagdaMi: false), 0, 1);
        duzen.Controls.Add(GrafikKarti("Kursiyer durumları", "Tüm kayıtlı kursiyerler", _durumlar, sagdaMi: true), 1, 1);
        duzen.Controls.Add(GrafikKarti("Eğitmen ders yükü", "Bu ay planlanan ve tamamlanan dersler", _egitmenler, sagdaMi: false), 0, 2);
        duzen.Controls.Add(GrafikKarti("Sınav başarısı", "Girilen sınavlarda geçme oranı", _sinavlar, sagdaMi: true), 1, 2);
        Controls.Add(duzen);
    }

    /// <summary>Ekran her gösterildiğinde (menüden tekrar açıldığında da) veriler yeniden okunur.</summary>
    protected override void OnParentChanged(EventArgs e)
    {
        base.OnParentChanged(e);
        if (Parent is not null)
            VerileriYukle();
    }

    /// <summary>İstatistikler iş katmanından okunur ve kutucuklarla grafiklere yazılır.</summary>
    private void VerileriYukle()
    {
        try
        {
            using var servisler = new Servisler(_oturum);
            DashboardVerisi veri = servisler.Istatistik.DashboardOzeti();
            KutucuklariGoster(veri);
            GrafikleriDoldur(veri);
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }

    // ---------- İçerik ----------

    /// <summary>Aktif kursiyer, bu ayki tahsilat, bekleyen alacak ve bu ayki ders kutucukları gösterilir.</summary>
    private void KutucuklariGoster(DashboardVerisi v)
    {
        _kutucuklar.Controls.Clear();
        Kutucuk(Tema.Simgeler.Kisiler, Tema.Birincil, v.AktifKursiyer.ToString(), "Aktif kursiyer", $"Toplam {v.ToplamKursiyer} kayıt");
        Kutucuk(Tema.Simgeler.Para, Tema.Basari, Metinler.TamPara(v.BuAyTahsilat), "Bu ayki tahsilat", DateTime.Today.ToString("MMMM yyyy"));
        Kutucuk(Tema.Simgeler.Belge, Tema.Uyari, Metinler.TamPara(v.BekleyenAlacak), "Bekleyen alacak", "Kursiyerlerin kalan borçları");
        Kutucuk(Tema.Simgeler.Takvim, Tema.Mor, v.BuAyDers.ToString(), "Bu ayki ders",
                $"{v.BuAyTamamlanan} tamamlandı, {v.BuAyDers - v.BuAyTamamlanan} planlı veya gelinmedi");
    }

    /// <summary>Bir özet kutucuğunu sıradaki sütuna ekler.</summary>
    private void Kutucuk(string simge, Color renk, string deger, string baslik, string altMetin)
    {
        int sira = _kutucuklar.Controls.Count;
        var kutucuk = new OzetKutucugu(simge, renk, deger, baslik, altMetin)
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, sira < 3 ? Bosluk : 0, Bosluk)
        };
        _kutucuklar.Controls.Add(kutucuk, sira, 0);
    }

    /// <summary>Grafiklere veriler verilir: aylık tahsilat, kursiyer durumları, eğitmen ders yükü, sınav başarısı.</summary>
    private void GrafikleriDoldur(DashboardVerisi v)
    {
        _tahsilat.Degerler = v.SonAylarTahsilat
            .Select(a => new GrafikDegeri(a.Ay.ToString("MMM"), (double)a.Tutar, Metinler.Para(a.Tutar)))
            .ToList();

        _durumlar.Degerler = v.KursiyerDurumlari
            .Select(d => new GrafikDegeri(Metinler.Durum(d.Key), d.Value, $"{d.Value} kişi"))
            .ToList();

        _egitmenler.Degerler = v.EgitmenYukleri
            .Select(y => new GrafikDegeri(y.Egitmen, y.DersSayisi, $"{y.DersSayisi} ders"))
            .ToList();

        _sinavlar.Degerler = new List<GrafikDegeri>
        {
            SinavDegeri("Teorik sınav", v.Teorik),
            SinavDegeri("Direksiyon sınavı", v.Direksiyon)
        };
    }

    /// <summary>Sınav başarı oranını grafikte gösterilecek değere çevirir.</summary>
    private static GrafikDegeri SinavDegeri(string ad, SinavBasarisi basari) =>
        new(ad, basari.Oran, basari.Toplam == 0 ? "Sınav yok" : $"%{basari.Oran:0}  ({basari.Gecen} / {basari.Toplam})");

    // ---------- Yerleşim ----------

    /// <summary>Başlık, açıklama ve altında grafik içeren kart. Sol sütundaki kartın sağında boşluk bırakılır.</summary>
    private static KartPanel GrafikKarti(string baslik, string aciklama, Control grafik, bool sagdaMi)
    {
        var kart = new KartPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(20, 16, 20, 16),
            Margin = new Padding(0, 0, sagdaMi ? 0 : Bosluk, Bosluk)
        };
        grafik.Dock = DockStyle.Fill;
        kart.Controls.Add(grafik);
        kart.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 12, BackColor = Tema.Kart });
        kart.Controls.Add(new Label { Text = aciklama, Font = Tema.Kucuk, ForeColor = Tema.SolukYazi, Dock = DockStyle.Top, Height = 20, BackColor = Tema.Kart });
        kart.Controls.Add(new Label { Text = baslik, Font = Tema.AltBaslik, ForeColor = Tema.Yazi, Dock = DockStyle.Top, Height = 28, BackColor = Tema.Kart });
        return kart;
    }

    /// <summary>Eksen için kısa tutar: 12.500 yerine "12,5 bin".</summary>
    private static string KisaTutar(double tutar) =>
        tutar >= 1000 ? $"{tutar / 1000:0.#} bin" : tutar.ToString("0");
}
