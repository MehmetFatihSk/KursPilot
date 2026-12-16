using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace SurucuKursu.UI.Ortak;

/// <summary>Köşeleri yuvarlatılmış, ince kenarlıklı beyaz kart (kendi kendini çizen panel).</summary>
public class KartPanel : Panel
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int KoseYaricapi { get; set; } = 10;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color KenarRengi { get; set; } = Tema.Kenar;

    /// <summary>Kartın varsayılan görünümü: beyaz zemin ve iç boşluk.</summary>
    public KartPanel()
    {
        BackColor = Tema.Kart;
        Padding = new Padding(16);
        DoubleBuffered = true;
        ResizeRedraw = true;
    }

    /// <summary>Kart, ince kenarlıklı ve köşeleri yuvarlatılmış olarak çizilir.</summary>
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        // Kartın dışında kalan köşeler ebeveynin rengiyle boyanır
        e.Graphics.Clear(Parent?.BackColor ?? Tema.Arkaplan);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using GraphicsPath yol = Cizim.YuvarlakDikdortgen(new Rectangle(0, 0, Width - 1, Height - 1), KoseYaricapi);
        using var firca = new SolidBrush(BackColor);
        using var kalem = new Pen(KenarRengi);
        e.Graphics.FillPath(firca, yol);
        e.Graphics.DrawPath(kalem, yol);
    }
}

/// <summary>Yan menüdeki bir öğe: simge + metin; üzerine gelince ve seçiliyken vurgulanır.</summary>
public class MenuDugmesi : Control
{
    private bool _uzerinde;
    private bool _secili;

    /// <summary>Menü düğmesi simgesi ve metniyle oluşturulur.</summary>
    public MenuDugmesi(string simge, string metin)
    {
        Simge = simge;
        Text = metin;
        Height = 42;
        Dock = DockStyle.Top;
        Cursor = Cursors.Hand;
        Font = Tema.Govde;
        ForeColor = Tema.YanMenuYazi;
        BackColor = Tema.YanMenu;
        DoubleBuffered = true;
    }

    public string Simge { get; }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Secili
    {
        get => _secili;
        set { _secili = value; Invalidate(); }
    }

    /// <summary>Fare düğmenin üzerine gelince düğme vurgulanır.</summary>
    protected override void OnMouseEnter(EventArgs e) { _uzerinde = true; Invalidate(); base.OnMouseEnter(e); }
    /// <summary>Fare düğmeden çıkınca vurgu kaldırılır.</summary>
    protected override void OnMouseLeave(EventArgs e) { _uzerinde = false; Invalidate(); base.OnMouseLeave(e); }

    /// <summary>Düğme çizilir: seçiliyse mavi, üzerindeyse koyu zemin; solda simge, yanında metin.</summary>
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.Clear(BackColor);

        var alan = new Rectangle(10, 3, Width - 20, Height - 6);
        if (_secili || _uzerinde)
        {
            using GraphicsPath yol = Cizim.YuvarlakDikdortgen(alan, 8);
            using var zemin = new SolidBrush(_secili ? Tema.Birincil : Tema.YanMenuUzeri);
            g.FillPath(zemin, yol);
        }

        Color yazi = _secili ? Color.White : ForeColor;
        using var simgeFont = Tema.Simge(12F);
        TextRenderer.DrawText(g, Simge, simgeFont, new Rectangle(alan.X + 12, alan.Y, 24, alan.Height), yazi,
                              TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(alan.X + 46, alan.Y, alan.Width - 50, alan.Height), yazi,
                              TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
    }
}

/// <summary>Yuvarlak köşeli renkli kare içinde beyaz simge (pencere başlıklarında). Renk verilmezse mavi olur.</summary>
public class SimgeKutusu : Control
{
    private readonly Color _renk;

    /// <summary>Simge kutusu verilen boyut ve renkle oluşturulur.</summary>
    public SimgeKutusu(string simge, int boyut = 44, Color? renk = null)
    {
        _renk = renk ?? Tema.Birincil;
        Text = simge;
        Size = new Size(boyut, boyut);
        Font = Tema.Simge(boyut / 3.1f);
        BackColor = Tema.YanMenu;
        DoubleBuffered = true;
    }

    /// <summary>Yuvarlak köşeli renkli kare ve ortasında beyaz simge çizilir.</summary>
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.Clear(Parent?.BackColor ?? Tema.YanMenu);
        using GraphicsPath yol = Cizim.YuvarlakDikdortgen(new Rectangle(0, 0, Width - 1, Height - 1), 10);
        using var firca = new SolidBrush(_renk);
        e.Graphics.FillPath(firca, yol);
        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, Color.White,
                              TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}

/// <summary>Ad soyadın baş harflerini gösteren renkli daire (profil resmi yerine).</summary>
public class AvatarDaire : Control
{
    /// <summary>Avatar, kişinin adının baş harfleriyle oluşturulur.</summary>
    public AvatarDaire(string adSoyad, int boyut = 40)
    {
        Text = Tema.BasHarfler(adSoyad);
        Size = new Size(boyut, boyut);
        Font = new Font(Tema.YaziAilesi + " Semibold", boyut / 3.2f);
        BackColor = Tema.Birincil;
        DoubleBuffered = true;
    }

    /// <summary>Renkli daire ve ortasında baş harfler çizilir.</summary>
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.Clear(Parent?.BackColor ?? Tema.YanMenu);
        using var firca = new SolidBrush(BackColor);
        e.Graphics.FillEllipse(firca, 0, 0, Width - 1, Height - 1);
        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, Color.White,
                              TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}

/// <summary>
/// Metin/sayı kutusunu iç boşluklu, ince kenarlı bir çerçeveye alır; kutu odaktayken kenar mavi olur.
/// (WinForms TextBox'ının kendi kenarlığı iç boşluk vermediği için.)
/// </summary>
public class KutuCercevesi : Panel
{
    private readonly Control _ic;

    /// <summary>İçteki kutunun kendi kenarlığı kapatılır, çerçeve uygulamanın görünümüyle çizilir.</summary>
    public KutuCercevesi(Control ic)
    {
        _ic = ic;
        BackColor = Tema.Kart;
        Padding = new Padding(10, 8, 10, 6);
        Height = 38;
        DoubleBuffered = true;
        ResizeRedraw = true;

        ic.BackColor = Tema.Kart;
        ic.Font = Tema.Govde;
        ic.GotFocus += (_, _) => Invalidate();
        ic.LostFocus += (_, _) => Invalidate();
        Click += (_, _) => ic.Focus();

        if (ic is TextBox t) t.BorderStyle = BorderStyle.None;
        if (ic is NumericUpDown n) n.BorderStyle = BorderStyle.None;
        if (ic is ComboBox c) c.FlatStyle = FlatStyle.Flat;

        if (ic is ComboBox or DateTimePicker)
        {
            // Bu kontrollerin kendi kenarlığı kapatılamaz: kenarlık, kontrolü biraz taşan
            // bir kırpma panelinin dışında bırakılarak gizlenir.
            int kenar = ic is DateTimePicker ? 2 : 1;
            Padding = new Padding(6, 8, 4, 8);
            var kirpma = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Kart };
            ic.Dock = DockStyle.None;
            kirpma.Controls.Add(ic);
            // Yerleşim her değiştiğinde (ilk gösterim, gizli alanın görünür olması, boyut) yeniden hesaplanır
            kirpma.Layout += (_, _) => ic.Bounds = new Rectangle(-kenar, (kirpma.Height - ic.Height) / 2,
                                                                 kirpma.Width + kenar * 2, ic.Height);
            Controls.Add(kirpma);
        }
        else
        {
            ic.Dock = DockStyle.Fill;
            Controls.Add(ic);
        }
    }

    /// <summary>Salt okunur görünüm: zemin gri olur.</summary>
    public void Kilitle()
    {
        BackColor = Color.FromArgb(248, 250, 252);
        _ic.BackColor = BackColor;
        if (_ic.Parent is { } kirpma && kirpma != this) kirpma.BackColor = BackColor;
        Invalidate();
    }

    /// <summary>Çerçeve çizilir; kutu odaktaysa kenar mavi ve kalın olur.</summary>
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using GraphicsPath yol = Cizim.YuvarlakDikdortgen(new Rectangle(0, 0, Width - 1, Height - 1), 6);
        using var kalem = new Pen(_ic.Focused ? Tema.Birincil : Tema.Kenar, _ic.Focused ? 1.6f : 1f);
        e.Graphics.DrawPath(kalem, yol);
    }

    /// <summary>Çerçevenin içi yuvarlak köşeli olarak boyanır.</summary>
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor ?? Tema.Kart);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using GraphicsPath yol = Cizim.YuvarlakDikdortgen(new Rectangle(0, 0, Width - 1, Height - 1), 6);
        using var firca = new SolidBrush(BackColor);
        e.Graphics.FillPath(firca, yol);
    }
}

/// <summary>
/// 1–5 arası yıldızla puan verme (ders performansı). Yıldızın üzerine gelince önizleme gösterir,
/// tıklayınca puanı seçer. DevExpress'teki RatingControl'ün yerini tutar.
/// </summary>
public class YildizPuani : Control
{
    private const int YildizSayisi = 5;
    private const int Boyut = 30;
    private int _puan;
    private int _onizleme;

    /// <summary>Yıldız puanı kontrolünün boyut ve görünüm ayarları.</summary>
    public YildizPuani()
    {
        DoubleBuffered = true;
        Height = 36;
        Cursor = Cursors.Hand;
        BackColor = Tema.Kart;
    }

    public event Action<int>? PuanDegisti;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Puan
    {
        get => _puan;
        set { _puan = Math.Clamp(value, 0, YildizSayisi); Invalidate(); PuanDegisti?.Invoke(_puan); }
    }

    /// <summary>Puanın anlamını yazıyla verir (ör. 4 için "İyi").</summary>
    public static string Aciklama(int puan) => puan switch
    {
        1 => "Çok zayıf",
        2 => "Gelişmeli",
        3 => "Orta",
        4 => "İyi",
        5 => "Çok iyi",
        _ => "Puan seçin"
    };

    /// <summary>Farenin bulunduğu yıldızın sırasını verir; yıldızların dışındaysa 0 döner.</summary>
    private int YildizAt(int x) => Enabled && x >= 0 && x < YildizSayisi * (Boyut + 4) ? x / (Boyut + 4) + 1 : 0;

    /// <summary>Fare bir yıldızın üzerindeyken o puan önizleme olarak gösterilir.</summary>
    protected override void OnMouseMove(MouseEventArgs e) { _onizleme = YildizAt(e.X); Invalidate(); base.OnMouseMove(e); }
    /// <summary>Fare çıkınca önizleme kaldırılır.</summary>
    protected override void OnMouseLeave(EventArgs e) { _onizleme = 0; Invalidate(); base.OnMouseLeave(e); }
    /// <summary>Tıklanan yıldız puan olarak seçilir.</summary>
    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (YildizAt(e.X) is int p and > 0) Puan = p;
    }

    /// <summary>Seçili veya önizlenen puana kadar olan yıldızlar dolu, diğerleri boş çizilir.</summary>
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);
        int dolu = _onizleme > 0 ? _onizleme : _puan;
        Color sari = Color.FromArgb(245, 158, 11);

        for (int i = 0; i < YildizSayisi; i++)
        {
            using GraphicsPath yildiz = YildizYolu(new RectangleF(i * (Boyut + 4), (Height - Boyut) / 2f, Boyut, Boyut));
            using var firca = new SolidBrush(i < dolu ? sari : Color.FromArgb(226, 232, 240));
            g.FillPath(firca, yildiz);
        }
        TextRenderer.DrawText(g, Aciklama(dolu), Tema.KucukKalin,
                              new Rectangle(YildizSayisi * (Boyut + 4) + 8, 0, Width, Height),
                              dolu > 0 ? Tema.Yazi : Tema.SolukYazi, TextFormatFlags.VerticalCenter);
    }

    /// <summary>Beş köşeli yıldız: dış ve iç yarıçaplarda sırayla 10 nokta.</summary>
    private static GraphicsPath YildizYolu(RectangleF r)
    {
        var noktalar = new PointF[10];
        float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2, dis = r.Width / 2, ic = dis * 0.42f;
        for (int i = 0; i < 10; i++)
        {
            double aci = -Math.PI / 2 + i * Math.PI / 5;
            float yaricap = i % 2 == 0 ? dis : ic;
            noktalar[i] = new PointF(cx + (float)(Math.Cos(aci) * yaricap), cy + (float)(Math.Sin(aci) * yaricap));
        }
        var yol = new GraphicsPath();
        yol.AddPolygon(noktalar);
        return yol;
    }
}

/// <summary>Ortak çizim yardımcıları.</summary>
public static class Cizim
{
    /// <summary>Köşeleri yuvarlatılmış dikdörtgen şeklini oluşturur (kartlar ve düğmeler için).</summary>
    public static GraphicsPath YuvarlakDikdortgen(Rectangle r, int yaricap)
    {
        int c = Math.Max(1, Math.Min(yaricap * 2, Math.Min(r.Width, r.Height)));
        var yol = new GraphicsPath();
        yol.AddArc(r.X, r.Y, c, c, 180, 90);
        yol.AddArc(r.Right - c, r.Y, c, c, 270, 90);
        yol.AddArc(r.Right - c, r.Bottom - c, c, c, 0, 90);
        yol.AddArc(r.X, r.Bottom - c, c, c, 90, 90);
        yol.CloseFigure();
        return yol;
    }

    /// <summary>Tablo hücresine "hap" şeklinde renkli durum rozeti çizer.</summary>
    public static void Rozet(Graphics g, Rectangle hucre, string metin, Color renk, Font font)
    {
        Size boyut = TextRenderer.MeasureText(metin, font);
        var alan = new Rectangle(hucre.X + 8, hucre.Y + (hucre.Height - 24) / 2, boyut.Width + 12, 24);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using GraphicsPath yol = YuvarlakDikdortgen(alan, 12);
        using var zemin = new SolidBrush(Tema.AcikTon(renk));
        g.FillPath(zemin, yol);
        TextRenderer.DrawText(g, metin, font, alan, renk, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    /// <summary>Simge yazı tipinden tek bir simgeyi etiket olarak verir.</summary>
    public static Label SimgeEtiketi(string simge, float boyut, Color renk) => new()
    {
        Text = simge,
        Font = Tema.Simge(boyut),
        ForeColor = renk,
        AutoSize = true,
        BackColor = Color.Transparent
    };
}

/// <summary>
/// Sohbet ekranındaki tek bir mesaj: yuvarlak köşeli balon içinde, satırlara bölünmüş metin.
/// Kullanıcının mesajı sağda ve mavi, asistanın mesajı solda ve gri zeminli gösterilir.
/// </summary>
public class MesajBalonu : Control
{
    private const int IcBosluk = 12;
    private const TextFormatFlags MetinBicimi =
        TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl;

    /// <summary>Balonun rengi mesajın kimden geldiğine göre belirlenir.</summary>
    public MesajBalonu(string metin, bool kullanicininMesaji)
    {
        Text = metin;
        KullanicininMesaji = kullanicininMesaji;
        Font = Tema.Govde;
        BackColor = kullanicininMesaji ? Tema.Birincil : Tema.Arkaplan;
        ForeColor = kullanicininMesaji ? Color.White : Tema.Yazi;
        DoubleBuffered = true;
    }

    public bool KullanicininMesaji { get; }

    /// <summary>
    /// Balonu metne göre boyutlandırır. Balon, mesaj alanının en fazla yüzde 75'i kadar genişler;
    /// kullanıcının mesajı sol boşlukla sağa yaslanır.
    /// </summary>
    public void Boyutla(int alanGenisligi)
    {
        int enFazla = Math.Max(120, alanGenisligi * 3 / 4) - IcBosluk * 2;
        Size metin = TextRenderer.MeasureText(Text, Font, new Size(enFazla, int.MaxValue), MetinBicimi);
        Size = new Size(metin.Width + IcBosluk * 2, metin.Height + IcBosluk * 2);
        int sol = KullanicininMesaji ? Math.Max(0, alanGenisligi - Width) : 0;
        Margin = new Padding(sol, 0, 0, 12);
    }

    /// <summary>Yuvarlak köşeli balon ve içinde satırlara bölünmüş metin çizilir.</summary>
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor ?? Tema.Kart);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using GraphicsPath yol = Cizim.YuvarlakDikdortgen(new Rectangle(0, 0, Width - 1, Height - 1), 12);
        using var firca = new SolidBrush(BackColor);
        e.Graphics.FillPath(firca, yol);
        var metinAlani = Rectangle.Inflate(ClientRectangle, -IcBosluk, -IcBosluk);
        TextRenderer.DrawText(e.Graphics, Text, Font, metinAlani, ForeColor, MetinBicimi);
    }
}

/// <summary>İlerleme çubuğundaki bir adımın durumu.</summary>
public enum AdimDurumu { Tamamlandi, Devam, Bekliyor }

/// <summary>İlerleme çubuğundaki tek bir adım: başlık, kısa açıklama ve durum.</summary>
public sealed record IlerlemeAdimi(string Baslik, string Aciklama, AdimDurumu Durum);

/// <summary>
/// Soldan sağa sıralı adımları birbirine bağlı dairelerle gösteren ilerleme çubuğu.
/// Tamamlanan adım yeşil ve onay işaretli, devam eden adım mavi, bekleyen adım gri çizilir.
/// </summary>
public class IlerlemeCubugu : Control
{
    private const int Cap = 34;
    private IReadOnlyList<IlerlemeAdimi> _adimlar = Array.Empty<IlerlemeAdimi>();

    /// <summary>İlerleme çubuğunun görünüm ayarları.</summary>
    public IlerlemeCubugu()
    {
        BackColor = Tema.Kart;
        DoubleBuffered = true;
        ResizeRedraw = true;
        Height = 100;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<IlerlemeAdimi> Adimlar
    {
        get => _adimlar;
        set { _adimlar = value; Invalidate(); }
    }

    /// <summary>Adımlar eşit aralıklarla çizilir: bağlantı çizgisi, daire, başlık ve açıklama.</summary>
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(BackColor);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        if (_adimlar.Count == 0)
            return;

        int sutun = Width / _adimlar.Count;
        for (int i = 0; i < _adimlar.Count; i++)
        {
            int merkez = sutun * i + sutun / 2;
            if (i < _adimlar.Count - 1)
                BaglantiCiz(e.Graphics, merkez, merkez + sutun, _adimlar[i].Durum == AdimDurumu.Tamamlandi);
            DaireCiz(e.Graphics, merkez, i + 1, _adimlar[i].Durum);
            MetinleriYaz(e.Graphics, new Rectangle(sutun * i, Cap + 10, sutun, Height - Cap - 10), _adimlar[i]);
        }
    }

    /// <summary>İki adım arasındaki çizgi çizilir; önceki adım tamamlandıysa yeşil olur.</summary>
    private static void BaglantiCiz(Graphics g, int x1, int x2, bool tamamlandi)
    {
        using var kalem = new Pen(tamamlandi ? Tema.Basari : Tema.Kenar, 3);
        g.DrawLine(kalem, x1 + Cap / 2 + 6, Cap / 2, x2 - Cap / 2 - 6, Cap / 2);
    }

    /// <summary>Adımın dairesi çizilir: tamamlandıysa yeşil ve onaylı, devam ediyorsa mavi, bekliyorsa gri.</summary>
    private static void DaireCiz(Graphics g, int merkez, int sira, AdimDurumu durum)
    {
        var alan = new Rectangle(merkez - Cap / 2, 0, Cap, Cap);
        Color renk = durum switch
        {
            AdimDurumu.Tamamlandi => Tema.Basari,
            AdimDurumu.Devam => Tema.Birincil,
            _ => Tema.Kenar
        };

        if (durum == AdimDurumu.Bekliyor)
        {
            using var kalem = new Pen(renk, 2);
            g.DrawEllipse(kalem, alan);
        }
        else
        {
            using var firca = new SolidBrush(renk);
            g.FillEllipse(firca, alan);
        }

        bool onay = durum == AdimDurumu.Tamamlandi;
        using Font font = onay ? Tema.Simge(12F) : new Font(Tema.YaziAilesi + " Semibold", 11F);
        TextRenderer.DrawText(g, onay ? Tema.Simgeler.Onay : sira.ToString(), font, alan,
                              durum == AdimDurumu.Bekliyor ? Tema.SolukYazi : Color.White,
                              TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    /// <summary>Adımın başlığı ve altına açıklaması yazılır.</summary>
    private static void MetinleriYaz(Graphics g, Rectangle alan, IlerlemeAdimi adim)
    {
        const TextFormatFlags orta = TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis;
        TextRenderer.DrawText(g, adim.Baslik, Tema.GovdeKalin, alan,
                              adim.Durum == AdimDurumu.Bekliyor ? Tema.SolukYazi : Tema.Yazi, orta);
        alan.Y += 22;
        TextRenderer.DrawText(g, adim.Aciklama, Tema.Kucuk, alan, Tema.SolukYazi, orta);
    }
}

/// <summary>Simge, büyük değer ve açıklama içeren özet kutucuğu (ana sayfa ve Dashboard'da).</summary>
public class OzetKutucugu : KartPanel
{
    /// <summary>Kutucuk oluşturulur: solda renkli simge, yanında başlık ve büyük değer, altta açıklama.</summary>
    public OzetKutucugu(string simge, Color renk, string deger, string baslik, string altMetin)
    {
        Size = new Size(262, 124);
        Padding = new Padding(18);

        var daire = new Label
        {
            Text = simge,
            Font = Tema.Simge(13F),
            ForeColor = renk,
            BackColor = Tema.AcikTon(renk),
            TextAlign = ContentAlignment.MiddleCenter,
            Size = new Size(40, 40),
            Location = new Point(18, 18)
        };
        var baslikEtiketi = new Label { Text = baslik, ForeColor = Tema.SolukYazi, Font = Tema.KucukKalin, AutoSize = true, Location = new Point(68, 20), BackColor = Tema.Kart };
        var degerEtiketi = new Label { Text = deger, Font = Tema.BuyukSayi, ForeColor = Tema.Yazi, AutoSize = true, Location = new Point(64, 38), BackColor = Tema.Kart };
        var alt = new Label
        {
            Text = altMetin,
            ForeColor = Tema.SolukYazi,
            Font = Tema.Kucuk,
            AutoEllipsis = true,
            Bounds = new Rectangle(18, 92, Width - 32, 20),
            Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top,
            BackColor = Tema.Kart
        };
        Controls.AddRange(new Control[] { daire, baslikEtiketi, degerEtiketi, alt });
    }
}
