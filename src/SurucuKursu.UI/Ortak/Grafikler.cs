using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace SurucuKursu.UI.Ortak;

/// <summary>Grafikteki bir değer: eksende/listede görünen ad, çizimde kullanılan sayı ve gösterilen metin.</summary>
public sealed record GrafikDegeri(string Etiket, double Deger, string DegerMetni);

/// <summary>
/// Kendi kendini çizen grafiklerin ortak atası. Değerleri tutar, boş veri mesajını gösterir;
/// fare bir çubuğun üzerine gelince çubuğu koyulaştırır ve değerini ipucu olarak gösterir.
/// Alt sınıflar yalnızca çizimi (GrafigiCiz) ve fare altındaki öğeyi bulmayı (OgeBul) tanımlar.
/// DevExpress'e geçildiğinde bu grafiklerin yerini ChartControl alacaktır.
/// </summary>
public abstract class GrafikBase : Control
{
    private const int UcYaricapi = 4;
    private readonly ToolTip _ipucu = new();
    private IReadOnlyList<GrafikDegeri> _degerler = Array.Empty<GrafikDegeri>();

    /// <summary>Grafiklerin ortak görünüm ayarları.</summary>
    protected GrafikBase()
    {
        BackColor = Tema.Kart;
        Font = Tema.Kucuk;
        DoubleBuffered = true;
        ResizeRedraw = true;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<GrafikDegeri> Degerler
    {
        get => _degerler;
        set { _degerler = value; Invalidate(); }
    }

    /// <summary>Farenin üzerinde olduğu öğenin sırası; hiçbirinin üzerinde değilse -1.</summary>
    protected int UzerindekiOge { get; private set; } = -1;

    /// <summary>Her grafik türü kendi çizimini yapar (çok biçimlilik).</summary>
    protected abstract void GrafigiCiz(Graphics g);

    /// <summary>Verilen noktadaki öğenin sırası; nokta bir öğenin alanında değilse -1.</summary>
    protected abstract int OgeBul(Point nokta);

    /// <summary>Veri yoksa "Gösterilecek veri yok" yazılır, varsa grafik çizilir.</summary>
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(BackColor);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        if (_degerler.All(d => d.Deger <= 0))
        {
            TextRenderer.DrawText(e.Graphics, "Gösterilecek veri yok.", Font, ClientRectangle, Tema.SolukYazi,
                                  TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }
        GrafigiCiz(e.Graphics);
    }

    /// <summary>Fare bir çubuğun üzerine gelince çubuk koyulaşır ve değeri ipucu olarak gösterilir.</summary>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int oge = OgeBul(e.Location);
        if (oge == UzerindekiOge)
            return;

        UzerindekiOge = oge;
        Invalidate();
        if (oge < 0)
            _ipucu.Hide(this);
        else
            _ipucu.Show($"{_degerler[oge].Etiket}: {_degerler[oge].DegerMetni}", this, e.X + 14, e.Y + 18);
    }

    /// <summary>Fare grafikten çıkınca vurgu ve ipucu kaldırılır.</summary>
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        UzerindekiOge = -1;
        _ipucu.Hide(this);
        Invalidate();
    }

    /// <summary>Farenin üzerindeki çubuk koyu, diğerleri normal mavi çizilir.</summary>
    protected Color CubukRengi(int sira) => sira == UzerindekiOge ? Tema.BirincilKoyu : Tema.Birincil;

    /// <summary>Çubuğu çizer: değerin bittiği uç yuvarlatılır, taban (başlangıç çizgisi) tarafı düz kalır.</summary>
    protected static void CubukCiz(Graphics g, Rectangle r, Color renk, bool dikey)
    {
        if (r.Width < 1 || r.Height < 1)
            return;

        int c = Math.Max(1, Math.Min(UcYaricapi * 2, Math.Min(r.Width, r.Height)));
        using var yol = new GraphicsPath();
        if (dikey)
        {
            yol.AddArc(r.X, r.Y, c, c, 180, 90);
            yol.AddArc(r.Right - c, r.Y, c, c, 270, 90);
            yol.AddLine(r.Right, r.Bottom, r.X, r.Bottom);
        }
        else
        {
            yol.AddLine(r.X, r.Bottom, r.X, r.Y);
            yol.AddArc(r.Right - c, r.Y, c, c, 270, 90);
            yol.AddArc(r.Right - c, r.Bottom - c, c, c, 0, 90);
        }
        yol.CloseFigure();

        using var firca = new SolidBrush(renk);
        g.FillPath(firca, yol);
    }
}

/// <summary>
/// Dikey sütun grafiği (ör. aylara göre tahsilat). Solda değer ekseni ve soluk yatay çizgiler vardır;
/// yalnızca son sütunun değeri yazılır, diğerleri fare ile üzerine gelince görünür.
/// </summary>
public class SutunGrafigi : GrafikBase
{
    private const int SolBosluk = 64;
    private const int UstBosluk = 24;
    private const int AltBosluk = 28;
    private const int SutunGenisligi = 24;
    private const int CizgiSayisi = 4;

    /// <summary>Eksendeki sayıların yazılış biçimi.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<double, string> EksenBicimi { get; set; } = d => d.ToString("N0");

    private Rectangle CizimAlani => new(SolBosluk, UstBosluk, Width - SolBosluk - 8, Height - UstBosluk - AltBosluk);

    private int DilimGenisligi => Math.Max(1, CizimAlani.Width / Math.Max(1, Degerler.Count));

    /// <summary>Sütun grafiği çizilir: eksen çizgileri, sütunlar, ay adları ve son ayın değeri.</summary>
    protected override void GrafigiCiz(Graphics g)
    {
        Rectangle alan = CizimAlani;
        double ust = EksenUstSiniri(Degerler.Max(d => d.Deger));
        EkseniCiz(g, alan, ust);

        for (int i = 0; i < Degerler.Count; i++)
        {
            int x = alan.X + DilimGenisligi * i;
            int yukseklik = (int)Math.Round(alan.Height * Degerler[i].Deger / ust);
            var sutun = new Rectangle(x + (DilimGenisligi - SutunGenisligi) / 2, alan.Bottom - yukseklik, SutunGenisligi, yukseklik);
            CubukCiz(g, sutun, CubukRengi(i), dikey: true);

            TextRenderer.DrawText(g, Degerler[i].Etiket, Font, new Rectangle(x, alan.Bottom + 6, DilimGenisligi, 18),
                                  Tema.SolukYazi, TextFormatFlags.HorizontalCenter);
            if (i == Degerler.Count - 1)
                TextRenderer.DrawText(g, Degerler[i].DegerMetni, Tema.KucukKalin, new Rectangle(x - 40, sutun.Y - 20, DilimGenisligi + 80, 18),
                                      Tema.Yazi, TextFormatFlags.HorizontalCenter);
        }
    }

    /// <summary>Soluk yatay çizgiler ve soldaki eksen değerleri.</summary>
    private void EkseniCiz(Graphics g, Rectangle alan, double ust)
    {
        using var kalem = new Pen(Tema.Kenar);
        for (int i = 0; i <= CizgiSayisi; i++)
        {
            int y = alan.Bottom - alan.Height * i / CizgiSayisi;
            g.DrawLine(kalem, alan.X, y, alan.Right, y);
            TextRenderer.DrawText(g, EksenBicimi(ust * i / CizgiSayisi), Font, new Rectangle(0, y - 9, SolBosluk - 10, 18),
                                  Tema.SolukYazi, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        }
    }

    /// <summary>Fare, sütunun bulunduğu dilimin herhangi bir yerindeyse o sütun seçilir (hedef sütundan geniştir).</summary>
    protected override int OgeBul(Point nokta)
    {
        Rectangle alan = CizimAlani;
        if (nokta.X < alan.X || nokta.X >= alan.X + DilimGenisligi * Degerler.Count || nokta.Y < alan.Y || nokta.Y > Height)
            return -1;
        return (nokta.X - alan.X) / DilimGenisligi;
    }

    /// <summary>
    /// En büyük değeri kapsayan ve dört eşit adıma bölünen yuvarlak üst sınır.
    /// Örnek: en büyük değer 23.000 ise adım 6.000, üst sınır 24.000 olur.
    /// </summary>
    private static double EksenUstSiniri(double enBuyuk)
    {
        double hamAdim = enBuyuk / CizgiSayisi;
        double basamak = Math.Pow(10, Math.Floor(Math.Log10(hamAdim)));
        double adim = new[] { 1, 1.5, 2, 2.5, 3, 4, 5, 6, 8, 10 }.Select(k => k * basamak).First(a => a >= hamAdim);
        return adim * CizgiSayisi;
    }
}

/// <summary>
/// Yatay çubuk listesi (ör. eğitmenlere göre ders sayısı). Solda ad, sağda çubuk ve ucunda değeri yazılır.
/// UstSinir verilirse (ör. yüzde için 100) çubuğun arkasına soluk bir iz çizilir.
/// </summary>
public class YatayCubukGrafigi : GrafikBase
{
    private const int EtiketGenisligi = 150;
    private const int DegerGenisligi = 100;
    private const int SatirYuksekligi = 38;
    private const int CubukKalinligi = 18;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public double? UstSinir { get; set; }

    /// <summary>Yatay çubuk grafiği çizilir: solda ad, ortada çubuk, sağda değer.</summary>
    protected override void GrafigiCiz(Graphics g)
    {
        double ust = UstSinir ?? Degerler.Max(d => d.Deger);
        int cubukAlani = Width - EtiketGenisligi - DegerGenisligi;

        for (int i = 0; i < Degerler.Count; i++)
        {
            int y = SatirYuksekligi * i + (SatirYuksekligi - CubukKalinligi) / 2;
            TextRenderer.DrawText(g, Degerler[i].Etiket, Tema.Govde, new Rectangle(0, SatirYuksekligi * i, EtiketGenisligi - 12, SatirYuksekligi),
                                  Tema.Yazi, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

            if (UstSinir is not null)
                CubukCiz(g, new Rectangle(EtiketGenisligi, y, cubukAlani, CubukKalinligi), Tema.Arkaplan, dikey: false);

            int uzunluk = (int)Math.Round(cubukAlani * Degerler[i].Deger / ust);
            CubukCiz(g, new Rectangle(EtiketGenisligi, y, uzunluk, CubukKalinligi), CubukRengi(i), dikey: false);

            int degerX = EtiketGenisligi + (UstSinir is null ? uzunluk : cubukAlani) + 10;
            TextRenderer.DrawText(g, Degerler[i].DegerMetni, Tema.KucukKalin, new Rectangle(degerX, SatirYuksekligi * i, DegerGenisligi, SatirYuksekligi),
                                  Tema.Yazi, TextFormatFlags.VerticalCenter);
        }
    }

    /// <summary>Farenin bulunduğu satırdaki çubuğun sırası bulunur.</summary>
    protected override int OgeBul(Point nokta)
    {
        int sira = nokta.Y / SatirYuksekligi;
        return nokta.Y >= 0 && sira < Degerler.Count ? sira : -1;
    }
}
