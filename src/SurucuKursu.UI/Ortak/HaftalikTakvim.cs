using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Globalization;

namespace SurucuKursu.UI.Ortak;

/// <summary>
/// Takvimde gösterilecek bir öğe (ders). Takvim, öğenin ne olduğunu bilmez; yalnızca çizer.
/// Tasinabilir öğeler fareyle sürüklenerek başka gün ve saate bırakılabilir.
/// </summary>
public sealed record TakvimOgesi(int Id, DateTime Baslangic, DateTime Bitis, string Baslik, string AltBaslik, Color Renk,
                                 bool Soluk = false, bool Tasinabilir = false);

/// <summary>
/// Kendi kendini çizen haftalık takvim (Pazartesi–Pazar, 08:00–20:00).
/// Aynı saatte birden fazla ders varsa yan yana dar sütunlara bölünür.
/// Derse tıklanınca <see cref="OgeTiklandi"/>, boş saate çift tıklanınca <see cref="BosSaatSecildi"/> olayı çalışır.
/// Taşınabilir bir ders sürüklenip bırakılınca <see cref="OgeTasindi"/> olayı çalışır; sürükleme sırasında
/// dersin yeni yeri 15 dakikalık adımlarla gösterilir, Esc sürüklemeyi iptal eder.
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

    // Sürükleme durumu
    private const int TasimaAdimi = 15;     // dakika
    private TakvimOgesi? _tutulan;          // fare basılıyken altındaki taşınabilir ders
    private Point _basmaNoktasi;
    private TimeSpan _tutmaFarki;           // farenin dersin başlangıcından ne kadar aşağıda tutulduğu
    private DateTime? _hedef;               // sürükleme başladıysa dersin bırakılacağı başlangıç zamanı
    private bool _tiklamayiYoksay;          // sürükleme bitince ardından gelen tıklama ders açmasın

    /// <summary>Takvimin görünüm ayarları; titremeyi önlemek için çift tamponlu çizim kullanılır.</summary>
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

    /// <summary>Bir ders sürüklenip yeni bir başlangıç zamanına bırakıldı.</summary>
    public event Action<TakvimOgesi, DateTime>? OgeTasindi;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateTime HaftaBasi
    {
        get => _haftaBasi;
        set { _haftaBasi = HaftaninPazartesi(value); Invalidate(); }
    }

    public DateTime HaftaSonu => _haftaBasi.AddDays(7);

    /// <summary>Verilen günün içinde bulunduğu haftanın pazartesi gününü verir.</summary>
    public static DateTime HaftaninPazartesi(DateTime gun) =>
        gun.Date.AddDays(-(((int)gun.DayOfWeek + 6) % 7));

    /// <summary>Takvimde gösterilecek dersleri verir ve takvimi yeniden çizer.</summary>
    public void OgeleriAyarla(IEnumerable<TakvimOgesi> ogeler)
    {
        _ogeler = ogeler.ToList();
        Invalidate();
    }

    // ---------- Ölçüler ----------

    private float GunGenisligi => (Width - SaatSutunu - 1) / 7f;
    private float SaatYuksekligi => Math.Max(24f, (Height - GunBasligi - 1) / (float)(BitisSaati - BaslangicSaati));

    /// <summary>Saatin takvimdeki dikey konumunu (piksel) hesaplar.</summary>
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

    /// <summary>Takvim katman katman çizilir: saat çizgileri, günler, dersler, şimdiki saat ve sürükleme hedefi.</summary>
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
        HedefiCiz(g);
    }

    /// <summary>Sürüklenen dersin bırakılacağı yeri kesik çizgili bir kutu ve yeni gün/saat bilgisiyle gösterir.</summary>
    private void HedefiCiz(Graphics g)
    {
        if (_tutulan is null || _hedef is not DateTime hedef)
            return;

        int gun = (hedef.Date - _haftaBasi).Days;
        DateTime bitis = hedef + (_tutulan.Bitis - _tutulan.Baslangic);
        var alan = new Rectangle((int)(SaatSutunu + gun * GunGenisligi + 3), (int)Y(hedef) + 1,
                                 (int)GunGenisligi - 6, Math.Max(18, (int)(Y(bitis) - Y(hedef)) - 2));

        using GraphicsPath yol = Cizim.YuvarlakDikdortgen(alan, 6);
        using var zemin = new SolidBrush(Color.FromArgb(200, Tema.BirincilAcik));
        using var kenar = new Pen(Tema.Birincil, 2) { DashStyle = DashStyle.Dash };
        g.FillPath(zemin, yol);
        g.DrawPath(kenar, yol);

        // Üst satırda yeni gün ve saat, altında dersin başlığı
        const TextFormatFlags tekSatir = TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
        var ustSatir = new Rectangle(alan.X + 8, alan.Y + 3, alan.Width - 12, 17);
        TextRenderer.DrawText(g, $"{hedef.ToString("ddd", Turkce)} {hedef:HH:mm} - {bitis:HH:mm}", Tema.KucukKalin,
                              ustSatir, Tema.BirincilKoyu, tekSatir);
        if (alan.Height > 34)
            TextRenderer.DrawText(g, _tutulan.Baslik, Tema.Kucuk, ustSatir with { Y = ustSatir.Y + 17 }, Tema.BirincilKoyu, tekSatir);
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

    /// <summary>Bir ders, rengi, başlığı ve alt başlığıyla yuvarlak köşeli kutu olarak çizilir.</summary>
    private void OgeCiz(Graphics g, TakvimOgesi oge, Rectangle alan)
    {
        bool uzerinde = ReferenceEquals(oge, _uzerindeki);
        bool suruklenen = _hedef is not null && ReferenceEquals(oge, _tutulan);   // eski yeri soluk görünür
        Color zemin = Tema.AcikTon(oge.Renk, suruklenen ? 0.95f : uzerinde ? 0.78f : 0.86f);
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

    /// <summary>Verilen noktadaki dersi bulur; boş alansa null döner.</summary>
    private TakvimOgesi? Bul(Point p) => _cizilenler.LastOrDefault(c => c.Alan.Contains(p)).Oge;

    /// <summary>Noktanın denk geldiği gün ve saat (gün, haftanın içinde kalacak şekilde sınırlanır).</summary>
    private DateTime NoktaninZamani(Point p)
    {
        int gun = Math.Clamp((int)((p.X - SaatSutunu) / GunGenisligi), 0, 6);
        double saat = BaslangicSaati + (p.Y - GunBasligi) / SaatYuksekligi;
        return _haftaBasi.AddDays(gun).AddHours(saat);
    }

    /// <summary>Taşınabilir bir derse basılınca ders tutulur; sürükleme fare oynayınca başlar.</summary>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        _tiklamayiYoksay = false;   // fare önceki sürüklemede takvimin dışında bırakıldıysa bayrak kalmasın
        if (e.Button != MouseButtons.Left || Bul(e.Location) is not { Tasinabilir: true } oge)
            return;

        // Sürükleme, fare birkaç piksel oynayınca başlar; o zamana kadar bu bir tıklamadır
        _tutulan = oge;
        _basmaNoktasi = e.Location;
        _tutmaFarki = NoktaninZamani(e.Location).TimeOfDay - oge.Baslangic.TimeOfDay;
        Focus();   // Esc tuşunu alabilmek için
    }

    /// <summary>Ders tutuluyorsa sürükleme güncellenir, değilse farenin üzerindeki ders vurgulanır.</summary>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_tutulan is not null && e.Button == MouseButtons.Left)
        {
            SuruklemeyiGuncelle(e.Location);
            return;
        }

        TakvimOgesi? oge = Bul(e.Location);
        if (!ReferenceEquals(oge, _uzerindeki))
        {
            _uzerindeki = oge;
            Cursor = oge is null ? Cursors.Default : Cursors.Hand;
            Invalidate();
        }
    }

    /// <summary>Fare yeterince oynadıysa sürüklemeyi başlatır ve hedef zamanı 15 dakikalık adıma yuvarlar.</summary>
    private void SuruklemeyiGuncelle(Point nokta)
    {
        Size esik = SystemInformation.DragSize;
        if (_hedef is null && Math.Abs(nokta.X - _basmaNoktasi.X) < esik.Width && Math.Abs(nokta.Y - _basmaNoktasi.Y) < esik.Height)
            return;

        DateTime zaman = NoktaninZamani(nokta) - _tutmaFarki;
        TimeSpan sure = _tutulan!.Bitis - _tutulan.Baslangic;
        double dakika = Math.Round(zaman.TimeOfDay.TotalMinutes / TasimaAdimi) * TasimaAdimi;
        dakika = Math.Clamp(dakika, BaslangicSaati * 60, BitisSaati * 60 - sure.TotalMinutes);   // ders takvimin dışına taşmasın

        DateTime hedef = zaman.Date.AddMinutes(dakika);
        Cursor = Cursors.SizeAll;
        if (hedef != _hedef)
        {
            _hedef = hedef;
            Invalidate();
        }
    }

    /// <summary>Fare bırakılınca sürükleme biter; ders yer değiştirdiyse taşıma olayı çalışır.</summary>
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || _tutulan is null)
            return;

        TakvimOgesi oge = _tutulan;
        DateTime? hedef = _hedef;
        SuruklemeyiBitir();
        if (hedef is null)
            return;   // fare oynamadı; bu bir tıklamadır

        _tiklamayiYoksay = true;
        if (hedef != oge.Baslangic)
            OgeTasindi?.Invoke(oge, hedef.Value);
    }

    /// <summary>Sürükleme sırasında Esc'ye basılırsa sürükleme iptal edilir.</summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Escape && _hedef is not null)
        {
            _tiklamayiYoksay = true;
            SuruklemeyiBitir();
        }
    }

    /// <summary>Fare başka bir pencereye kaçarsa (ör. bir mesaj kutusu açılırsa) sürükleme iptal edilir.</summary>
    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (!Capture && _tutulan is not null)
            SuruklemeyiBitir();
    }

    /// <summary>Sürükleme bilgileri temizlenir ve takvim yeniden çizilir.</summary>
    private void SuruklemeyiBitir()
    {
        _tutulan = null;
        _hedef = null;
        Cursor = Cursors.Default;
        Invalidate();
    }

    /// <summary>Fare takvimden çıkınca vurgu kaldırılır.</summary>
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _uzerindeki = null;
        Invalidate();
    }

    /// <summary>Bir derse tıklanınca dersi açma olayı çalışır; sürüklemenin ardından gelen tıklama yok sayılır.</summary>
    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (_tiklamayiYoksay)
        {
            _tiklamayiYoksay = false;
            return;
        }
        if (e.Button == MouseButtons.Left && Bul(e.Location) is { } oge)
            OgeTiklandi?.Invoke(oge);
    }

    /// <summary>Boş bir saate çift tıklanınca o saat yarım saate yuvarlanır ve ders planlama olayı çalışır.</summary>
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
