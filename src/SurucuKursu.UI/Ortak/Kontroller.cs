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

    public KartPanel()
    {
        BackColor = Tema.Kart;
        Padding = new Padding(16);
        DoubleBuffered = true;
        ResizeRedraw = true;
    }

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

    protected override void OnMouseEnter(EventArgs e) { _uzerinde = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _uzerinde = false; Invalidate(); base.OnMouseLeave(e); }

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

/// <summary>Ad soyadın baş harflerini gösteren renkli daire (profil resmi yerine).</summary>
public class AvatarDaire : Control
{
    public AvatarDaire(string adSoyad, int boyut = 40)
    {
        Text = Tema.BasHarfler(adSoyad);
        Size = new Size(boyut, boyut);
        Font = new Font(Tema.YaziAilesi + " Semibold", boyut / 3.2f);
        BackColor = Tema.Birincil;
        DoubleBuffered = true;
    }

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
            kirpma.Resize += (_, _) => ic.Bounds = new Rectangle(-kenar, (kirpma.Height - ic.Height) / 2,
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

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using GraphicsPath yol = Cizim.YuvarlakDikdortgen(new Rectangle(0, 0, Width - 1, Height - 1), 6);
        using var kalem = new Pen(_ic.Focused ? Tema.Birincil : Tema.Kenar, _ic.Focused ? 1.6f : 1f);
        e.Graphics.DrawPath(kalem, yol);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor ?? Tema.Kart);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using GraphicsPath yol = Cizim.YuvarlakDikdortgen(new Rectangle(0, 0, Width - 1, Height - 1), 6);
        using var firca = new SolidBrush(BackColor);
        e.Graphics.FillPath(firca, yol);
    }
}

/// <summary>Ortak çizim yardımcıları.</summary>
public static class Cizim
{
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
