using SurucuKursu.Business;
using SurucuKursu.Business.Common;
using SurucuKursu.Business.Services;
using SurucuKursu.Entities.Entities;
using SurucuKursu.UI.Ortak;

namespace SurucuKursu.UI.Ekranlar;

/// <summary>
/// Raporlar (yönetici ve sekreter): ödeme dökümü, eğitmen ders yükü ve borç durumu.
/// Seçilen rapor ekranda tablo olarak gösterilir; Excel'e (CSV) aktarılabilir veya yazdırılabilir.
/// </summary>
public class RaporlarSayfasi : UserControl
{
    /// <summary>Bir rapor türü: adı, tarih aralığı kullanıp kullanmadığı ve tabloyu oluşturan metot.</summary>
    private sealed record RaporTanimi(string Ad, bool TarihAraligiVar, Func<Servisler, DateTime, DateTime, RaporTablosu> Olustur)
    {
        /// <summary>Rapor seçim listesinde raporun adı görünür.</summary>
        public override string ToString() => Ad;
    }

    private static readonly RaporTanimi[] Raporlar =
    {
        new("Ödeme dökümü", true, OdemeDokumu),
        new("Eğitmen ders yükü", true, EgitmenDersYuku),
        new("Borç durumu", false, (s, _, _) => BorcDurumu(s))
    };

    private readonly Oturum _oturum;
    private readonly ComboBox _rapor;
    private readonly DateTimePicker _baslangic;
    private readonly DateTimePicker _bitis;
    private readonly Button _aktar;
    private readonly Button _yazdir;
    private readonly Label _baslik;
    private readonly Label _aciklama;
    private readonly Label _ozet;
    private readonly DataGridView _tablo;
    private RaporTablosu? _gosterilen;

    /// <summary>Raporlar sayfası kurulur: üstte rapor ve tarih seçimi, altta rapor tablosu.</summary>
    public RaporlarSayfasi(Oturum oturum)
    {
        _oturum = oturum;
        BackColor = Tema.Arkaplan;

        _rapor = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        _rapor.Items.AddRange(Raporlar);
        _baslangic = TarihSecici(new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1));
        _bitis = TarihSecici(DateTime.Today);
        _aktar = Tema.YeniDugme("Excel'e Aktar", DugmeTuru.Ikincil);
        _aktar.Click += (_, _) => ExceleAktar();
        _yazdir = Tema.YeniDugme("Yazdır", DugmeTuru.Birincil);
        _yazdir.Click += (_, _) => Yazdir();

        _baslik = new Label { Font = Tema.AltBaslik, ForeColor = Tema.Yazi, Dock = DockStyle.Top, Height = 28, BackColor = Tema.Kart };
        _aciklama = new Label { Font = Tema.Kucuk, ForeColor = Tema.SolukYazi, Dock = DockStyle.Top, Height = 30, BackColor = Tema.Kart };
        _ozet = new Label { Font = Tema.GovdeKalin, ForeColor = Tema.Yazi, Dock = DockStyle.Bottom, Height = 36, TextAlign = ContentAlignment.BottomLeft, BackColor = Tema.Kart };
        _tablo = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToResizeRows = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        Tema.Tablo(_tablo);

        var icerik = new KartPanel { Dock = DockStyle.Fill, Padding = new Padding(20, 16, 20, 16) };
        icerik.Controls.AddRange(new Control[] { _tablo, _ozet, _aciklama, _baslik });
        Controls.Add(icerik);
        Controls.Add(new Panel { Dock = DockStyle.Top, Height = 20 });
        Controls.Add(UstKart());

        _rapor.SelectedIndexChanged += (_, _) => RaporuGoster();
        _baslangic.ValueChanged += (_, _) => TarihDegisti(_baslangic);
        _bitis.ValueChanged += (_, _) => TarihDegisti(_bitis);
        _rapor.SelectedIndex = 0;
    }

    // ---------- Yerleşim ----------

    /// <summary>Üst kart: rapor seçimi, tarih aralığı; sağda dışa aktarma ve yazdırma düğmeleri.</summary>
    private Panel UstKart()
    {
        var kart = new KartPanel { Dock = DockStyle.Top, Height = 76, Padding = new Padding(20, 18, 20, 18) };
        var secimler = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, BackColor = Tema.Kart };
        secimler.Controls.Add(Etiket("Rapor"));
        secimler.Controls.Add(new KutuCercevesi(_rapor) { Width = 220, Margin = new Padding(0, 0, 24, 0) });
        secimler.Controls.Add(Etiket("Başlangıç"));
        secimler.Controls.Add(new KutuCercevesi(_baslangic) { Width = 140, Margin = new Padding(0, 0, 16, 0) });
        secimler.Controls.Add(Etiket("Bitiş"));
        secimler.Controls.Add(new KutuCercevesi(_bitis) { Width = 140, Margin = new Padding(0) });

        var dugmeler = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, WrapContents = false, BackColor = Tema.Kart };
        _aktar.Margin = new Padding(0, 1, 10, 0);
        _yazdir.Margin = new Padding(0, 1, 0, 0);
        dugmeler.Controls.AddRange(new Control[] { _aktar, _yazdir });

        kart.Controls.Add(secimler);
        kart.Controls.Add(dugmeler);
        return kart;
    }

    /// <summary>Seçim kutularının yanındaki küçük başlık.</summary>
    private static Label Etiket(string metin) =>
        new() { Text = metin, AutoSize = true, ForeColor = Tema.SolukYazi, Font = Tema.KucukKalin, Margin = new Padding(0, 10, 8, 0), BackColor = Tema.Kart };

    /// <summary>Gün.ay.yıl biçiminde tarih seçici oluşturur.</summary>
    private static DateTimePicker TarihSecici(DateTime deger) =>
        new() { Format = DateTimePickerFormat.Custom, CustomFormat = "dd.MM.yyyy", Value = deger };

    // ---------- Rapor gösterimi ----------

    /// <summary>Başlangıç bitişten sonraya alınırsa diğer tarih de aynı güne çekilir.</summary>
    private void TarihDegisti(DateTimePicker degisen)
    {
        if (_baslangic.Value.Date > _bitis.Value.Date)
        {
            if (degisen == _baslangic)
                _bitis.Value = _baslangic.Value;
            else
                _baslangic.Value = _bitis.Value;
        }
        RaporuGoster();
    }

    /// <summary>Seçilen rapor iş katmanından hazırlanır ve tabloda gösterilir.</summary>
    private void RaporuGoster()
    {
        if (_rapor.SelectedItem is not RaporTanimi tanim)
            return;

        _baslangic.Enabled = _bitis.Enabled = tanim.TarihAraligiVar;
        try
        {
            using var servisler = new Servisler(_oturum);
            TabloyuDoldur(tanim.Olustur(servisler, _baslangic.Value.Date, _bitis.Value.Date));
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }

    /// <summary>Raporun başlığı, açıklaması, sütunları, satırları ve özeti ekrana yazılır.</summary>
    private void TabloyuDoldur(RaporTablosu rapor)
    {
        _gosterilen = rapor;
        _baslik.Text = rapor.Baslik;
        _aciklama.Text = rapor.Aciklama;
        _ozet.Text = rapor.Ozet;
        _aktar.Enabled = _yazdir.Enabled = rapor.Satirlar.Count > 0;

        _tablo.Columns.Clear();
        foreach (RaporSutunu sutun in rapor.Sutunlar)
        {
            int sira = _tablo.Columns.Add(sutun.Baslik, sutun.Baslik);
            if (sutun.SagaYasli)
            {
                _tablo.Columns[sira].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                _tablo.Columns[sira].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                _tablo.Columns[sira].DefaultCellStyle.Padding = new Padding(0, 0, 12, 0);
            }
        }
        foreach (string[] satir in rapor.Satirlar)
            _tablo.Rows.Add(satir);
        _tablo.ClearSelection();
    }

    // ---------- Dışa aktarma ve yazdırma ----------

    /// <summary>Rapor, kullanıcının seçtiği yere CSV dosyası olarak kaydedilir.</summary>
    private void ExceleAktar()
    {
        if (_gosterilen is null)
            return;

        using var pencere = new SaveFileDialog
        {
            Filter = "Excel için CSV (*.csv)|*.csv",
            FileName = $"{_gosterilen.Baslik} {DateTime.Today:yyyy-MM-dd}.csv"
        };
        if (pencere.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            _gosterilen.CsvOlarakKaydet(pencere.FileName);
            Mesaj.Bilgi($"Rapor kaydedildi:\n{pencere.FileName}");
        }
        catch (IOException ex)
        {
            Mesaj.Uyari("Dosya kaydedilemedi. Dosya başka bir programda açık olabilir.\n" + ex.Message);
        }
    }

    /// <summary>Raporun baskı önizlemesini açar.</summary>
    private void Yazdir()
    {
        if (_gosterilen is not null)
            RaporYazdirici.OnizlemeGoster(this, _gosterilen);
    }

    // ---------- Raporların içeriği ----------

    /// <summary>Tarih aralığını "gg.aa.yyyy - gg.aa.yyyy arası" biçiminde yazar.</summary>
    private static string AralikMetni(DateTime baslangic, DateTime bitis) =>
        $"{baslangic:dd.MM.yyyy} - {bitis:dd.MM.yyyy} arası";

    /// <summary>Ödeme dökümü raporu: tarih aralığındaki ödemeler ve ödeme tiplerine göre toplamlar.</summary>
    private static RaporTablosu OdemeDokumu(Servisler s, DateTime baslangic, DateTime bitis)
    {
        List<Odeme> odemeler = s.Istatistik.OdemeDokumu(baslangic, bitis);
        var rapor = new RaporTablosu("Ödeme dökümü", AralikMetni(baslangic, bitis) + " alınan ödemeler",
            new RaporSutunu("Tarih"), new RaporSutunu("Kursiyer"), new RaporSutunu("Ödeme tipi"),
            new RaporSutunu("Açıklama"), new RaporSutunu("Tutar", SagaYasli: true));

        foreach (Odeme o in odemeler)
            rapor.SatirEkle(o.Tarih.ToString("dd.MM.yyyy"), o.Kursiyer?.AdSoyad ?? "", Metinler.OdemeTipiMetni(o.OdemeTipi),
                            o.Aciklama ?? "", Metinler.Para(o.Tutar));

        IEnumerable<string> tipler = odemeler.GroupBy(o => o.OdemeTipi)
            .Select(g => $"{Metinler.OdemeTipiMetni(g.Key)}: {Metinler.Para(g.Sum(o => o.Tutar))}");
        rapor.Ozet = $"{odemeler.Count} ödeme, toplam {Metinler.Para(odemeler.Sum(o => o.Tutar))}" +
                     (odemeler.Count > 0 ? "   (" + string.Join(", ", tipler) + ")" : "");
        return rapor;
    }

    /// <summary>Eğitmen ders yükü raporu: her eğitmenin ders sayıları, saati ve ortalama puanı.</summary>
    private static RaporTablosu EgitmenDersYuku(Servisler s, DateTime baslangic, DateTime bitis)
    {
        List<EgitmenRaporSatiri> satirlar = s.Istatistik.EgitmenDersYukleri(baslangic, bitis);
        var rapor = new RaporTablosu("Eğitmen ders yükü", AralikMetni(baslangic, bitis) + " direksiyon dersleri",
            new RaporSutunu("Eğitmen"), new RaporSutunu("Tamamlanan", true), new RaporSutunu("Planlı", true),
            new RaporSutunu("Gelmedi", true), new RaporSutunu("İptal", true), new RaporSutunu("Ders saati", true),
            new RaporSutunu("Ortalama puan", true));

        foreach (EgitmenRaporSatiri r in satirlar)
            rapor.SatirEkle(r.Egitmen, r.Tamamlanan.ToString(), r.Planli.ToString(), r.Gelmedi.ToString(), r.Iptal.ToString(),
                            r.TamamlananSaat.ToString("0.#"), r.OrtalamaPuan is double p ? $"{p:0.0} / 5" : "-");

        rapor.Ozet = $"{satirlar.Count} eğitmen, {satirlar.Sum(r => r.Tamamlanan)} tamamlanan ders, " +
                     $"toplam {satirlar.Sum(r => r.TamamlananSaat):0.#} saat";
        return rapor;
    }

    /// <summary>Borç durumu raporu: kursiyerlerin ücreti, ödediği ve kalan borcu, en borçlu üstte.</summary>
    private static RaporTablosu BorcDurumu(Servisler s)
    {
        List<Kursiyer> kursiyerler = s.Istatistik.BorcDurumu().OrderByDescending(k => k.KalanBorc).ToList();
        var rapor = new RaporTablosu("Borç durumu", $"{DateTime.Today:dd.MM.yyyy} itibarıyla kursa devam eden kursiyerler",
            new RaporSutunu("Kursiyer"), new RaporSutunu("Telefon"), new RaporSutunu("Sınıf"), new RaporSutunu("Durum"),
            new RaporSutunu("Kurs ücreti", true), new RaporSutunu("Ödenen", true), new RaporSutunu("Kalan borç", true));

        foreach (Kursiyer k in kursiyerler)
            rapor.SatirEkle(k.AdSoyad, Metinler.Telefon(k.Telefon), k.EhliyetSinifi?.Kod ?? "", Metinler.Durum(k.Durum),
                            Metinler.Para(k.EhliyetSinifi?.Ucret ?? 0), Metinler.Para(k.ToplamOdenen), Metinler.Para(Math.Max(0, k.KalanBorc)));

        int borclu = kursiyerler.Count(k => k.KalanBorc > 0);
        rapor.Ozet = $"{kursiyerler.Count} kursiyer, {borclu} kişinin borcu var, toplam alacak " +
                     Metinler.Para(kursiyerler.Sum(k => Math.Max(0, k.KalanBorc)));
        return rapor;
    }
}
