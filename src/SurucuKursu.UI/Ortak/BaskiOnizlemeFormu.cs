using System.Drawing.Printing;

namespace SurucuKursu.UI.Ortak;

/// <summary>
/// Uygulamanın kendi baskı önizleme penceresi (Windows'un standart PrintPreviewDialog'u yerine).
/// Üstte başlık, sayfa gezinme, yakınlaştırma ve "Yazdır" düğmesi; ortada sayfanın önizlemesi bulunur.
/// "Yazdır", yazıcı seçme penceresini açar; oradan "Microsoft Print to PDF" seçilerek PDF de alınabilir.
/// </summary>
public class BaskiOnizlemeFormu : Form
{
    private static readonly double[] YakinlikAdimlari = { 0.5, 0.75, 1.0, 1.25, 1.5, 2.0 };

    private readonly PrintDocument _belge;
    private readonly PrintPreviewControl _onizleme;
    private readonly Label _sayfaBilgisi;
    private int _sayfaSayisi;
    private int _yakinlikSirasi = -1;   // -1: sayfa pencereye sığdırılır

    /// <summary>Önizleme penceresi kurulur: üstte araç çubuğu, altta sayfa önizlemesi.</summary>
    public BaskiOnizlemeFormu(PrintDocument belge, string baslik)
    {
        _belge = belge;
        Text = "Baskı önizleme - " + baslik;
        Size = new Size(1000, 780);
        MinimumSize = new Size(760, 520);
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        BackColor = Tema.Arkaplan;
        Font = Tema.Govde;

        _onizleme = new PrintPreviewControl
        {
            Dock = DockStyle.Fill,
            Document = belge,
            AutoZoom = true,
            BackColor = Tema.Arkaplan,
            UseAntiAlias = true
        };
        _sayfaBilgisi = new Label { AutoSize = true, ForeColor = Tema.SolukYazi, Font = Tema.KucukKalin, Margin = new Padding(12, 10, 12, 0), Text = "Sayfa 1" };

        // Önizleme oluşturulurken sayfalar sayılır
        belge.BeginPrint += (_, _) => _sayfaSayisi = 0;
        belge.PrintPage += (_, _) => _sayfaSayisi++;
        belge.EndPrint += (_, _) =>
        {
            if (IsHandleCreated && !IsDisposed)   // "Yazdır" sonrası pencere kapanmış olabilir
                BeginInvoke(SayfaBilgisiniYaz);
        };

        var alan = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 16, 24, 16) };
        alan.Controls.Add(_onizleme);
        Controls.Add(alan);
        Controls.Add(AracCubugu(baslik));
    }

    // ---------- Yerleşim ----------

    /// <summary>Üst çubuk: solda simge ve başlık, sağda sayfa gezinme, yakınlaştırma ve "Yazdır".</summary>
    private Panel AracCubugu(string baslik)
    {
        var cubuk = new Panel { Dock = DockStyle.Top, Height = 72, BackColor = Tema.YanMenu, Padding = new Padding(20, 14, 20, 14) };

        var simge = new SimgeKutusu(Tema.Simgeler.Yazici) { Location = new Point(20, 14) };
        var baslikEtiketi = new Label
        {
            Text = baslik,
            Font = new Font(Tema.YaziAilesi + " Semibold", 14F),
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(76, 14),
            BackColor = Tema.YanMenu
        };
        var aciklama = new Label
        {
            Text = "Baskı önizleme. PDF için yazıcı olarak \"Microsoft Print to PDF\" seçin.",
            Font = Tema.Kucuk,
            ForeColor = Tema.YanMenuYazi,
            AutoSize = true,
            Location = new Point(77, 42),
            BackColor = Tema.YanMenu
        };

        var dugmeler = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, WrapContents = false, BackColor = Tema.YanMenu };
        _sayfaBilgisi.BackColor = Tema.YanMenu;
        _sayfaBilgisi.ForeColor = Tema.YanMenuYazi;
        dugmeler.Controls.Add(SimgeDugmesi(Tema.Simgeler.Geri, "Önceki sayfa", () => SayfaDegistir(-1)));
        dugmeler.Controls.Add(_sayfaBilgisi);
        dugmeler.Controls.Add(SimgeDugmesi(Tema.Simgeler.Ileri, "Sonraki sayfa", () => SayfaDegistir(1)));
        dugmeler.Controls.Add(SimgeDugmesi(Tema.Simgeler.Kucult, "Uzaklaştır", () => Yakinlastir(-1), solBosluk: 16));
        dugmeler.Controls.Add(SimgeDugmesi(Tema.Simgeler.Buyut, "Yakınlaştır", () => Yakinlastir(1)));

        Button yazdir = Tema.YeniDugme("Yazdır", DugmeTuru.Birincil);
        yazdir.Margin = new Padding(16, 3, 0, 0);
        yazdir.Click += (_, _) => Yazdir();
        dugmeler.Controls.Add(yazdir);

        cubuk.Controls.AddRange(new Control[] { simge, baslikEtiketi, aciklama, dugmeler });
        return cubuk;
    }

    /// <summary>Koyu çubuk üzerinde duran, simgeli kare düğme.</summary>
    private Button SimgeDugmesi(string simge, string aciklama, Action tiklaninca, int solBosluk = 4)
    {
        var dugme = new Button
        {
            Text = simge,
            Font = Tema.Simge(10F),
            ForeColor = Color.White,
            BackColor = Tema.YanMenuUzeri,
            FlatStyle = FlatStyle.Flat,
            Size = new Size(38, 36),
            Margin = new Padding(solBosluk, 3, 0, 0),
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };
        dugme.FlatAppearance.BorderSize = 0;
        dugme.FlatAppearance.MouseOverBackColor = Tema.Birincil;
        new ToolTip().SetToolTip(dugme, aciklama);
        dugme.Click += (_, _) => tiklaninca();
        return dugme;
    }

    // ---------- İşlemler ----------

    /// <summary>Kaçıncı sayfada olunduğunu ve toplam sayfa sayısını yazar.</summary>
    private void SayfaBilgisiniYaz() =>
        _sayfaBilgisi.Text = $"Sayfa {_onizleme.StartPage + 1} / {Math.Max(1, _sayfaSayisi)}";

    /// <summary>Önceki veya sonraki sayfaya geçer.</summary>
    private void SayfaDegistir(int fark)
    {
        _onizleme.StartPage = Math.Clamp(_onizleme.StartPage + fark, 0, Math.Max(0, _sayfaSayisi - 1));
        SayfaBilgisiniYaz();
    }

    /// <summary>Yakınlığı bir adım değiştirir. İlk basışta "pencereye sığdır" görünümünden %100'e geçilir.</summary>
    private void Yakinlastir(int fark)
    {
        _yakinlikSirasi = _yakinlikSirasi < 0
            ? Array.IndexOf(YakinlikAdimlari, 1.0)
            : Math.Clamp(_yakinlikSirasi + fark, 0, YakinlikAdimlari.Length - 1);
        _onizleme.Zoom = YakinlikAdimlari[_yakinlikSirasi];
    }

    /// <summary>Yazıcı seçme penceresini açar; onaylanırsa belge seçilen yazıcıya gönderilir.</summary>
    private void Yazdir()
    {
        using var secim = new PrintDialog { Document = _belge, UseEXDialog = true, AllowSomePages = false };
        if (secim.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            _belge.Print();
            Close();
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }
}
