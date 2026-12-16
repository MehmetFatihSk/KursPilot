using SurucuKursu.Business;
using SurucuKursu.Business.Common;
using SurucuKursu.Entities.Entities;
using SurucuKursu.Entities.Enums;
using SurucuKursu.UI.Ortak;

namespace SurucuKursu.UI.Ekranlar;

/// <summary>
/// Kursiyer Panelim (kursiyer hesabıyla giriş yapınca): ehliyet sürecindeki ilerleme adımları,
/// alınan derslerin geçmişi (eğitmen notlarıyla birlikte) ve kursiyerin kayıtlı bilgileri.
/// Ödemeler ve sınavlar ayrı ekranlarda (Ödemelerim, Sınavlarım) gösterilir.
/// </summary>
public class KursiyerPanelimSayfasi : UserControl
{
    /// <summary>Ders geçmişi tablosundaki bir satır.</summary>
    private sealed record DersSatiri(string Tarih, string Egitmen, string Arac, string Durum, string Performans,
                                     string EgitmenNotu, DersDurumu DurumDegeri);

    private readonly Oturum _oturum;
    private readonly IlerlemeCubugu _ilerleme = new() { Dock = DockStyle.Fill };
    private readonly DataGridView _dersler;
    private readonly TableLayoutPanel _bilgiler;
    private readonly Label _dersYok = new()
    {
        Text = "Henüz dersiniz yok. Dersleriniz planlandığında burada görünür.",
        ForeColor = Tema.SolukYazi,
        AutoSize = true,
        Location = new Point(12, 60),
        BackColor = Tema.Kart,
        Visible = false
    };

    /// <summary>Panel kurulur: üstte ehliyet süreci, altta ders geçmişi ve kişisel bilgiler.</summary>
    public KursiyerPanelimSayfasi(Oturum oturum)
    {
        _oturum = oturum;
        BackColor = Tema.Arkaplan;

        _dersler = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToResizeRows = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells   // kısa sütunlar içeriğe göre, not sütunu kalan alana yayılır
        };
        Tema.Tablo(_dersler);
        _dersler.CellPainting += DurumRozetiCiz;
        _dersler.DataBindingComplete += (_, _) => _dersler.ClearSelection();
        _dersler.Controls.Add(_dersYok);

        _bilgiler = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, BackColor = Tema.Kart };
        _bilgiler.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        _bilgiler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var altAlan = new Panel { Dock = DockStyle.Fill };
        altAlan.Controls.Add(Kart("Ders geçmişim", _dersler, DockStyle.Fill));
        altAlan.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 20 });
        altAlan.Controls.Add(BilgilerKarti());

        Controls.Add(altAlan);
        Controls.Add(new Panel { Dock = DockStyle.Top, Height = 20 });
        Controls.Add(Kart("Ehliyet sürecim", _ilerleme, DockStyle.Top, yukseklik: 172));
    }

    /// <summary>Sayfa açılınca kursiyerin kendi bilgileri yüklenir.</summary>
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        try
        {
            using var servisler = new Servisler(_oturum);
            Kursiyer ben = servisler.Kursiyer.KendiBilgilerim();
            _ilerleme.Adimlar = Adimlar(ben);
            DersleriGoster(ben);
            BilgileriGoster(ben);
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }

    // ---------- Yerleşim ----------

    /// <summary>Başlıklı beyaz kart; içerik başlığın altına yerleşir.</summary>
    private static KartPanel Kart(string baslik, Control icerik, DockStyle yerlesim, int yukseklik = 0)
    {
        var kart = new KartPanel { Dock = yerlesim, Height = yukseklik, Padding = new Padding(20, 16, 20, 16) };
        kart.Controls.Add(icerik);
        kart.Controls.Add(new Label { Text = baslik, Font = Tema.AltBaslik, ForeColor = Tema.Yazi, Dock = DockStyle.Top, Height = 40, BackColor = Tema.Kart });
        return kart;
    }

    /// <summary>Kişisel bilgilerin gösterildiği kart.</summary>
    private KartPanel BilgilerKarti()
    {
        KartPanel kart = Kart("Bilgilerim", _bilgiler, DockStyle.Right);
        kart.Width = 340;
        var not = new Label
        {
            Text = "Bilgilerinizde bir hata varsa kurs ofisine başvurabilirsiniz.",
            Font = Tema.Kucuk,
            ForeColor = Tema.SolukYazi,
            Dock = DockStyle.Bottom,
            Height = 36,
            TextAlign = ContentAlignment.BottomLeft,
            BackColor = Tema.Kart
        };
        kart.Controls.Add(not);
        return kart;
    }

    // ---------- İlerleme adımları ----------

    /// <summary>Kayıttan mezuniyete beş adım; her adımın durumu kursiyerin ders ve sınav kayıtlarından çıkarılır.</summary>
    private static List<IlerlemeAdimi> Adimlar(Kursiyer ben)
    {
        List<TeorikSinav> teorik = ben.Sinavlar.OfType<TeorikSinav>().ToList();
        List<DireksiyonSinavi> direksiyon = ben.Sinavlar.OfType<DireksiyonSinavi>().ToList();
        bool teorikGecti = teorik.Any(s => s.BasariliMi());
        bool direksiyonGecti = direksiyon.Any(s => s.BasariliMi());
        double saat = ben.TamamlananDireksiyonSaati;
        int gereken = ben.EhliyetSinifi?.GerekliDireksiyonSaati ?? 0;
        bool egitimBitti = saat >= gereken;

        return new List<IlerlemeAdimi>
        {
            new("Kayıt", ben.KayitTarihi.ToString("dd.MM.yyyy"), AdimDurumu.Tamamlandi),
            new("Teorik sınav", SinavAciklamasi(teorik), teorikGecti ? AdimDurumu.Tamamlandi : AdimDurumu.Devam),
            new("Direksiyon eğitimi", $"{saat:0.#} / {gereken} saat", egitimBitti ? AdimDurumu.Tamamlandi : AdimDurumu.Devam),
            new("Direksiyon sınavı", SinavAciklamasi(direksiyon),
                direksiyonGecti ? AdimDurumu.Tamamlandi : teorikGecti && egitimBitti ? AdimDurumu.Devam : AdimDurumu.Bekliyor),
            new("Ehliyet", ben.Durum == KursiyerDurumu.Mezun ? "Mezun oldunuz" : "Sınavlardan sonra",
                ben.Durum == KursiyerDurumu.Mezun ? AdimDurumu.Tamamlandi : AdimDurumu.Bekliyor)
        };
    }

    /// <summary>Sınavın durumu: girilmedi, geçti (kaçıncı denemede) veya kaldı (kaç deneme).</summary>
    private static string SinavAciklamasi(IReadOnlyCollection<Sinav> sinavlar)
    {
        if (sinavlar.Count == 0)
            return "Henüz girilmedi";
        Sinav? gecilen = sinavlar.FirstOrDefault(s => s.BasariliMi());
        return gecilen is not null ? $"Geçti ({gecilen.DenemeNo}. deneme)" : $"Kaldı ({sinavlar.Count} deneme)";
    }

    // ---------- Ders geçmişi ----------

    /// <summary>Kursiyerin bütün dersleri, en yenisi üstte, tabloya yazılır.</summary>
    private void DersleriGoster(Kursiyer ben)
    {
        _dersler.DataSource = ben.Dersler
            .OrderByDescending(d => d.BaslangicZamani)
            .Select(d => new DersSatiri(
                d.BaslangicZamani.ToString("dd.MM.yyyy HH:mm"),
                d.Egitmen?.AdSoyad ?? "",
                d.Arac?.Plaka ?? "",
                Metinler.DersDurumuMetni(d.Durum),
                d.Performans is int p ? $"{p} / 5" : "",
                d.EgitmenNotu ?? "",
                d.Durum))
            .ToList();

        _dersler.Columns[nameof(DersSatiri.DurumDegeri)]!.Visible = false;
        _dersler.Columns[nameof(DersSatiri.Egitmen)]!.HeaderText = "Eğitmen";
        _dersler.Columns[nameof(DersSatiri.Arac)]!.HeaderText = "Araç";
        _dersler.Columns[nameof(DersSatiri.Performans)]!.HeaderText = "Puan";
        _dersler.Columns[nameof(DersSatiri.Durum)]!.MinimumWidth = 130;
        _dersler.Columns[nameof(DersSatiri.EgitmenNotu)]!.HeaderText = "Eğitmen notu";
        _dersler.Columns[nameof(DersSatiri.EgitmenNotu)]!.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        _dersYok.Visible = _dersler.Rows.Count == 0;
    }

    /// <summary>Durum sütununu düz metin yerine renkli rozet olarak çizer.</summary>
    private void DurumRozetiCiz(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || _dersler.Columns[e.ColumnIndex].Name != nameof(DersSatiri.Durum))
            return;
        if (_dersler.Rows[e.RowIndex].DataBoundItem is not DersSatiri satir)
            return;

        e.PaintBackground(e.CellBounds, true);
        Cizim.Rozet(e.Graphics!, e.CellBounds, satir.Durum, Metinler.DersRengi(satir.DurumDegeri), Tema.KucukKalin);
        e.Handled = true;
    }

    // ---------- Bilgilerim ----------

    /// <summary>Kursiyerin bilgileri satır satır yazılır; T.C. numarasının bir kısmı gizlenir.</summary>
    private void BilgileriGoster(Kursiyer ben)
    {
        BilgiSatiri("Ad Soyad", ben.AdSoyad);
        BilgiSatiri("T.C. Kimlik No", GizliTcNo(ben.TcNo));
        BilgiSatiri("Telefon", Metinler.Telefon(ben.Telefon));
        BilgiSatiri("E-posta", ben.Email ?? "Kayıtlı değil");
        BilgiSatiri("Ehliyet sınıfı", $"{ben.EhliyetSinifi?.Kod} ({ben.EhliyetSinifi?.Aciklama})");
        BilgiSatiri("Kayıt tarihi", ben.KayitTarihi.ToString("dd MMMM yyyy"));
        BilgiSatiri("Kurs durumu", Metinler.Durum(ben.Durum));
        BilgiSatiri("Kalan borç", Metinler.Para(Math.Max(0, ben.KalanBorc)));
    }

    /// <summary>Solda başlık, sağda değer olan bir bilgi satırı ekler.</summary>
    private void BilgiSatiri(string baslik, string deger)
    {
        _bilgiler.Controls.Add(new Label { Text = baslik, Font = Tema.Kucuk, ForeColor = Tema.SolukYazi, AutoSize = true, Margin = new Padding(0, 6, 0, 10), BackColor = Tema.Kart });
        _bilgiler.Controls.Add(new Label { Text = deger, Font = Tema.GovdeKalin, ForeColor = Tema.Yazi, AutoSize = true, MaximumSize = new Size(180, 0), Margin = new Padding(0, 5, 0, 10), BackColor = Tema.Kart });
    }

    /// <summary>T.C. Kimlik No'nun yalnızca ilk üç ve son iki hanesi gösterilir.</summary>
    private static string GizliTcNo(string tcNo) =>
        tcNo.Length == 11 ? tcNo[..3] + new string('*', 6) + tcNo[^2..] : tcNo;
}
