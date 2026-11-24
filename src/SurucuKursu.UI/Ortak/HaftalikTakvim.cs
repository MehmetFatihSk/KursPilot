using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Globalization;

namespace SurucuKursu.UI.Ortak;

/// <summary>Takvimde gösterilecek bir öğe (ders). Takvim, öğenin ne olduğunu bilmez; yalnızca çizer.</summary>
public sealed record TakvimOgesi(int Id, DateTime Baslangic, DateTime Bitis, string Baslik, string AltBaslik, Color Renk,
                                 bool Soluk = false);

/// <summary>
/// Kendi kendini çizen haftalık takvim (Pazartesi–Pazar, 08:00–20:00).
/// Aynı saatte birden fazla ders varsa yan yana dar sütunlara bölünür.
/// Derse tıklanınca <see cref="OgeTiklandi"/>, boş saate çift tıklanınca <see cref="BosSaatSecildi"/> olayı çalışır.
/// DevExpress'e geçildiğinde bunun yerini SchedulerControl alacak.
/// </summary>
public class HaftalikTakvim : Control
{
    private const int BaslangicSaati = 8;
    private const int BitisSaati = 20;
    private const int SaatSutunu = 56;
    private const int GunBasligi = 48;

    private static readonly CultureInfo Turkce = new("tr-TR");

    private List<TakvimOgesi> _ogeler = new();
    private readonly List<(TakvimOgesi Oge, Rectangle Alan)> _cizilenler = new();
    private TakvimOgesi? _uzerindeki;
    private DateTime _haftaBasi = HaftaninPazartesi(DateTime.Today);

    public HaftalikTakvim()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Tema.Kart;
        Font = Tema.Kucuk;
        Cursor = Cursors.Default;
    }

    /// <summary>Bir derse tıklandı.</summary>
    public event Action<TakvimOgesi>? OgeTiklandi;

    /// <summary>Boş bir saate çift tıklandı (yarım saate yuvarlanmış zaman).</summary>
    public event Action<DateTime>? BosSaatSecildi;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateTime HaftaBasi
    {
        get => _haftaBasi;
        set { _haftaBasi = HaftaninPazartesi(value); Invalidate(); }
    }

    public DateTime HaftaSonu => _haftaBasi.AddDays(7);

    public static DateTime HaftaninPazartesi(DateTime gun) =>
        gun.Date.AddDays(-(((int)gun.DayOfWeek + 6) % 7));

    public void OgeleriAyarla(IEnumerable<TakvimOgesi> ogeler)
    {
        _ogeler = ogeler.ToList();
        Invalidate();
    }

    // ---------- Ölçüler ----------

    private float GunGenisligi => (Width - SaatSutunu - 1) / 7f;
    private float SaatYuksekligi => Math.Max(24f, (Height - GunBasligi - 1) / (float)(BitisSaati - BaslangicSaati));

    private float Y(DateTime zaman) =>
        GunBasligi + (float)((zaman.TimeOfDay.TotalHours - BaslangicSaati) * SaatYuksekligi);

    // ---------- Çizim ----------

    /// <summary>Haftanın kaçıncı günü bugün (0 = Pazartesi); bugün bu haftada değilse -1.</summary>
    private int BugununSutunu
    {
        get
        {
            int gun = (DateTime.Today - _haftaBasi).Days;
            return gun is >= 0 and < 7 ? gun : -1;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.Clear(BackColor);

        SaatCizgileriniCiz(g);
        GunleriCiz(g);
        OgeleriCiz(g);
        SimdikiSaatiCiz(g);
    }

    /// <summary>Bugünün sütununu hafif maviye boyar; saat ve yarım saat çizgilerini ve saat etiketlerini çizer.</summary>
    private void SaatCizgileriniCiz(Graphics g)
    {
        if (BugununSutunu >= 0)
        {
            using var vurgu = new SolidBrush(Color.FromArgb(246, 249, 255));
            g.FillRectangle(vurgu, SaatSutunu + BugununSutunu * GunGenisligi, 0, GunGenisligi, Height);
        }

        using var cizgi = new Pen(Tema.Kenar);
        using var yarimCizgi = new Pen(Color.FromArgb(241, 245, 249));
        for (int s = BaslangicSaati; s <= BitisSaati; s++)
        {
            float y = GunBasligi + (s - BaslangicSaati) * SaatYuksekligi;
            g.DrawLine(cizgi, SaatSutunu, y, Width, y);
            if (s < BitisSaati)
                g.DrawLine(yarimCizgi, SaatSutunu, y + SaatYuksekligi / 2, Width, y + SaatYuksekligi / 2);
            TextRenderer.DrawText(g, $"{s:00}:00", Font, new Rectangle(0, (int)y - 8, SaatSutunu - 8, 16), Tema.SolukYazi,
                                  TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        }
    }

    /// <summary>Gün sütunlarının dikey çizgileri ile gün adı ve tarih başlıkları (bugün mavi).</summary>
    private void GunleriCiz(Graphics g)
    {
        using var cizgi = new Pen(Tema.Kenar);
        for (int i = 0; i < 7; i++)
        {
            DateTime gun = _haftaBasi.AddDays(i);
            int x = (int)(SaatSutunu + i * GunGenisligi), genislik = (int)GunGenisligi;
            bool bugunMu = i == BugununSutunu;
            g.DrawLine(cizgi, x, 0, x, Height);
            TextRenderer.DrawText(g, gun.ToString("ddd", Turkce).ToUpper(Turkce), Tema.KucukKalin, new Rectangle(x, 6, genislik, 18),
                                  bugunMu ? Tema.Birincil : Tema.SolukYazi, TextFormatFlags.HorizontalCenter);
            TextRenderer.DrawText(g, gun.Day.ToString(), bugunMu ? Tema.AltBaslik : Tema.GovdeKalin, new Rectangle(x, 22, genislik, 22),
                                  bugunMu ? Tema.Birincil : Tema.Yazi, TextFormatFlags.HorizontalCenter);
        }
        g.DrawLine(cizgi, SaatSutunu, GunBasligi, Width, GunBasligi);
    }

    /// <summary>Her günün derslerini çizer; tıklama için çizildikleri alanları saklar.</summary>
    private void OgeleriCiz(Graphics g)
    {
        _cizilenler.Clear();
        float gunG = GunGenisligi;
        for (int i = 0; i < 7; i++)
        {
            DateTime gun = _haftaBasi.AddDays(i);
            var gunun = _ogeler.Where(o => o.Baslangic.Date == gun).OrderBy(o => o.Baslangic).ToList();
            foreach (var (oge, serit, seritSayisi) in Seritlere(gunun))
            {
                float x = SaatSutunu + i * gunG + 3 + serit * (gunG - 6) / seritSayisi;
                float w = (gunG - 6) / seritSayisi - 3;
                float y1 = Math.Max(GunBasligi + 1, Y(oge.Baslangic)), y2 = Math.Min(Height - 2, Y(oge.Bitis));
                var alan = new Rectangle((int)x, (int)y1 + 1, (int)w, Math.Max(18, (int)(y2 - y1) - 2));
                OgeCiz(g, oge, alan);
                _cizilenler.Add((oge, alan));
            }
        }
    }

    /// <summary>Bugünün sütununda şu anki saati kırmızı çizgi ve noktayla gösterir.</summary>
    private void SimdikiSaatiCiz(Graphics g)
    {
        if (BugununSutunu < 0 || DateTime.Now.Hour is < BaslangicSaati or >= BitisSaati)
            return;

        float y = Y(DateTime.Now), x = SaatSutunu + BugununSutunu * GunGenisligi;
        using var kirmizi = new Pen(Tema.Tehlike, 2);
        g.DrawLine(kirmizi, x, y, x + GunGenisligi, y);
        using var nokta = new SolidBrush(Tema.Tehlike);
        g.FillEllipse(nokta, x - 4, y - 4, 8, 8);
    }

    private void OgeCiz(Graphics g, TakvimOgesi oge, Rectangle alan)
    {
        bool uzerinde = ReferenceEquals(oge, _uzerindeki);
        Color zemin = Tema.AcikTon(oge.Renk, uzerinde ? 0.78f : 0.86f);
        using GraphicsPath yol = Cizim.YuvarlakDikdortgen(alan, 6);
        using var firca = new SolidBrush(zemin);
        g.FillPath(firca, yol);
        using var serit = new SolidBrush(oge.Renk);
        g.FillRectangle(serit, alan.X, alan.Y + 3, 4, alan.Height - 6);

        Color yazi = oge.Soluk ? Tema.SolukYazi : Tema.Yazi;
        var metinAlani = new Rectangle(alan.X + 8, alan.Y + 3, alan.Width - 10, alan.Height - 4);
        string ust = $"{oge.Baslangic:HH:mm}  {oge.Baslik}";
        TextRenderer.DrawText(g, ust, Tema.KucukKalin, metinAlani, yazi,
                              TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
        if (alan.Height > 34)
            TextRenderer.DrawText(g, oge.AltBaslik, Tema.Kucuk, new Rectangle(metinAlani.X, metinAlani.Y + 17, metinAlani.Width, metinAlani.Height - 17),
                                  Tema.SolukYazi, TextFormatFlags.EndEllipsis | TextFormatFlags.WordBreak);
    }

    /// <summary>Zamanı kesişen öğeleri yan yana şeritlere dağıtır (aynı saatteki farklı eğitmenlerin dersleri).</summary>
    private static IEnumerable<(TakvimOgesi Oge, int Serit, int SeritSayisi)> Seritlere(List<TakvimOgesi> gunun)
    {
        var sonuc = new List<(TakvimOgesi, int, int)>();
        var grup = new List<(TakvimOgesi Oge, int Serit)>();
        DateTime grupBitis = DateTime.MinValue;

        void GrubuKapat()
        {
            int sayi = grup.Count == 0 ? 1 : grup.Max(x => x.Serit) + 1;
            sonuc.AddRange(grup.Select(x => (x.Oge, x.Serit, sayi)));
            grup.Clear();
        }

        foreach (TakvimOgesi oge in gunun)
        {
            if (oge.Baslangic >= grupBitis) GrubuKapat();
            // Bu öğenin sığdığı ilk boş şerit
            int serit = 0;
            while (grup.Any(x => x.Serit == serit && x.Oge.Bitis > oge.Baslangic)) serit++;
            grup.Add((oge, serit));
            if (oge.Bitis > grupBitis) grupBitis = oge.Bitis;
        }
        GrubuKapat();
        return sonuc;
    }

    // ---------- Fare ----------

    private TakvimOgesi? Bul(Point p) => _cizilenler.LastOrDefault(c => c.Alan.Contains(p)).Oge;

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        TakvimOgesi? oge = Bul(e.Location);
        if (!ReferenceEquals(oge, _uzerindeki))
        {
            _uzerindeki = oge;
            Cursor = oge is null ? Cursors.Default : Cursors.Hand;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _uzerindeki = null;
        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button == MouseButtons.Left && Bul(e.Location) is { } oge)
            OgeTiklandi?.Invoke(oge);
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (e.Button != MouseButtons.Left || Bul(e.Location) is not null || e.X < SaatSutunu || e.Y < GunBasligi)
            return;

        int gun = (int)((e.X - SaatSutunu) / GunGenisligi);
        double saat = BaslangicSaati + (e.Y - GunBasligi) / SaatYuksekligi;
        double yarim = Math.Floor(saat * 2) / 2;   // yarım saate yuvarla
        if (gun is >= 0 and < 7 && yarim < BitisSaati)
            BosSaatSecildi?.Invoke(_haftaBasi.AddDays(gun).AddHours(yarim));
    }
}
