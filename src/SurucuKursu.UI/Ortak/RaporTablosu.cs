using System.Drawing.Printing;
using System.Text;

namespace SurucuKursu.UI.Ortak;

/// <summary>Rapordaki bir sütun: başlığı ve sayılar için sağa yaslanıp yaslanmayacağı.</summary>
public sealed record RaporSutunu(string Baslik, bool SagaYasli = false);

/// <summary>
/// Ekranda, yazdırmada ve dışa aktarmada aynı şekilde kullanılan rapor içeriği:
/// başlık, açıklama, sütunlar, metin olarak biçimlenmiş satırlar ve alttaki özet satırı.
/// </summary>
public sealed class RaporTablosu
{
    private readonly List<string[]> _satirlar = new();

    /// <summary>Rapor başlığı, açıklaması ve sütunlarıyla oluşturulur; satırlar sonra eklenir.</summary>
    public RaporTablosu(string baslik, string aciklama, params RaporSutunu[] sutunlar)
    {
        Baslik = baslik;
        Aciklama = aciklama;
        Sutunlar = sutunlar;
    }

    public string Baslik { get; }
    public string Aciklama { get; }
    public IReadOnlyList<RaporSutunu> Sutunlar { get; }
    public IReadOnlyList<string[]> Satirlar => _satirlar;

    /// <summary>Tablonun altında gösterilen toplam bilgisi (ör. "12 ödeme, toplam 34.000,00 ₺").</summary>
    public string Ozet { get; set; } = "";

    /// <summary>Rapora bir satır ekler; hücre sayısı sütun sayısıyla aynı olmalıdır.</summary>
    public void SatirEkle(params string[] hucreler)
    {
        if (hucreler.Length != Sutunlar.Count)
            throw new ArgumentException("Hücre sayısı sütun sayısıyla aynı olmalıdır.");
        _satirlar.Add(hucreler);
    }

    /// <summary>
    /// Raporu Excel'in açabileceği CSV dosyasına yazar. Türkçe Excel ayırıcı olarak noktalı virgül bekler;
    /// Türkçe karakterlerin doğru görünmesi için dosya UTF-8 (BOM'lu) kaydedilir.
    /// </summary>
    public void CsvOlarakKaydet(string dosyaYolu)
    {
        var sb = new StringBuilder();
        sb.AppendLine(CsvSatiri(new[] { Baslik }));
        sb.AppendLine(CsvSatiri(new[] { Aciklama }));
        sb.AppendLine();
        sb.AppendLine(CsvSatiri(Sutunlar.Select(s => s.Baslik)));
        foreach (string[] satir in _satirlar)
            sb.AppendLine(CsvSatiri(satir));
        sb.AppendLine();
        sb.AppendLine(CsvSatiri(new[] { Ozet }));
        File.WriteAllText(dosyaYolu, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    /// <summary>Hücreleri noktalı virgülle birleştirir; tırnak, ayırıcı veya satır sonu içeren hücre tırnak içine alınır.</summary>
    private static string CsvSatiri(IEnumerable<string> hucreler) =>
        string.Join(";", hucreler.Select(h =>
            h.IndexOfAny(new[] { ';', '"', '\n', '\r' }) >= 0 ? "\"" + h.Replace("\"", "\"\"") + "\"" : h));
}

/// <summary>
/// Raporu yazıcıya (veya "Microsoft Print to PDF" ile PDF'e) gönderir. Sütun genişlikleri içeriğe göre
/// hesaplanıp sayfa genişliğine ölçeklenir; satırlar sayfaya sığmadığında yeni sayfaya geçilir.
/// DevExpress'e geçildiğinde yerini XtraReports alacaktır.
/// </summary>
public class RaporYazdirici : PrintDocument
{
    private static readonly Font BaslikYazisi = new(Tema.YaziAilesi, 14F, FontStyle.Bold);
    private static readonly Font GovdeYazisi = new(Tema.YaziAilesi, 9F);
    private static readonly Font KalinYazi = new(Tema.YaziAilesi, 9F, FontStyle.Bold);

    private readonly RaporTablosu _rapor;
    private float[]? _genislikler;
    private int _siradakiSatir;
    private int _sayfa;

    /// <summary>Yazdırılacak rapor verilir; geniş raporlar yatay sayfaya basılır.</summary>
    public RaporYazdirici(RaporTablosu rapor)
    {
        _rapor = rapor;
        DocumentName = rapor.Baslik;
        DefaultPageSettings.Landscape = rapor.Sutunlar.Count > 6;   // geniş raporlar yatay sayfaya basılır
    }

    /// <summary>Baskı önizlemesini açar; oradan yazıcıya veya "Microsoft Print to PDF" ile PDF'e basılabilir.</summary>
    public static void OnizlemeGoster(IWin32Window sahip, RaporTablosu rapor)
    {
        using var belge = new RaporYazdirici(rapor);
        using var onizleme = new BaskiOnizlemeFormu(belge, rapor.Baslik);
        onizleme.ShowDialog(sahip);
    }

    /// <summary>Yazdırma başlarken sayfa ve satır sayaçları sıfırlanır.</summary>
    protected override void OnBeginPrint(PrintEventArgs e)
    {
        base.OnBeginPrint(e);
        _siradakiSatir = 0;
        _sayfa = 0;
        _genislikler = null;
    }

    /// <summary>Bir sayfa basılır: ilk sayfada başlık, her sayfada sütun başlıkları ve sığdığı kadar satır; son sayfada özet.</summary>
    protected override void OnPrintPage(PrintPageEventArgs e)
    {
        base.OnPrintPage(e);
        Graphics g = e.Graphics!;
        Rectangle alan = e.MarginBounds;
        _genislikler ??= SutunGenislikleri(g, alan.Width);
        _sayfa++;

        float y = alan.Top;
        if (_sayfa == 1)
            y = BaslikYaz(g, alan, y);

        float satirYuksekligi = GovdeYazisi.GetHeight(g) + 10;
        y = SatirCiz(g, alan.Left, y, satirYuksekligi, _rapor.Sutunlar.Select(s => s.Baslik).ToArray(), baslikSatiri: true);

        while (_siradakiSatir < _rapor.Satirlar.Count && y + satirYuksekligi <= alan.Bottom)
            y = SatirCiz(g, alan.Left, y, satirYuksekligi, _rapor.Satirlar[_siradakiSatir++], baslikSatiri: false);

        bool bitti = _siradakiSatir >= _rapor.Satirlar.Count;
        if (bitti)
            g.DrawString(_rapor.Ozet, KalinYazi, Brushes.Black, alan.Left, y + 10);

        AltBilgiYaz(g, e.MarginBounds);
        e.HasMorePages = !bitti;
    }

    /// <summary>Raporun başlığı ve açıklaması yazılır.</summary>
    private float BaslikYaz(Graphics g, Rectangle alan, float y)
    {
        g.DrawString(_rapor.Baslik, BaslikYazisi, Brushes.Black, alan.Left, y);
        y += BaslikYazisi.GetHeight(g) + 4;
        g.DrawString(_rapor.Aciklama, GovdeYazisi, Brushes.DimGray, alan.Left, y);
        return y + GovdeYazisi.GetHeight(g) + 16;
    }

    /// <summary>Tablonun bir satırı çizilir; başlık satırı gri zeminli ve kalındır.</summary>
    private float SatirCiz(Graphics g, float x, float y, float yukseklik, string[] hucreler, bool baslikSatiri)
    {
        float[] genislikler = _genislikler!;
        float genislik = genislikler.Sum();
        if (baslikSatiri)
            g.FillRectangle(Brushes.Gainsboro, x, y, genislik, yukseklik);

        for (int i = 0; i < hucreler.Length; i++)
        {
            using var bicim = new StringFormat
            {
                Alignment = _rapor.Sutunlar[i].SagaYasli ? StringAlignment.Far : StringAlignment.Near,
                LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter,
                FormatFlags = StringFormatFlags.NoWrap
            };
            var hucre = new RectangleF(x + 4, y, genislikler[i] - 8, yukseklik);
            g.DrawString(hucreler[i], baslikSatiri ? KalinYazi : GovdeYazisi, Brushes.Black, hucre, bicim);
            x += genislikler[i];
        }

        g.DrawLine(Pens.LightGray, x - genislik, y + yukseklik, x, y + yukseklik);
        return y + yukseklik;
    }

    /// <summary>Sayfanın altına uygulama adı, basım tarihi ve sayfa numarası yazılır.</summary>
    private void AltBilgiYaz(Graphics g, Rectangle alan)
    {
        float y = alan.Bottom + 12;
        g.DrawString($"KursPilot  -  {DateTime.Now:dd.MM.yyyy HH:mm}", GovdeYazisi, Brushes.DimGray, alan.Left, y);
        using var saga = new StringFormat { Alignment = StringAlignment.Far };
        g.DrawString($"Sayfa {_sayfa}", GovdeYazisi, Brushes.DimGray, new RectangleF(alan.Left, y, alan.Width, 20), saga);
    }

    /// <summary>
    /// Her sütun en uzun içeriği kadar geniş tutulur (tek sütun sayfanın en fazla %40'ı);
    /// toplam genişlik sayfaya sığacak şekilde orantılı ölçeklenir.
    /// </summary>
    private float[] SutunGenislikleri(Graphics g, float sayfaGenisligi)
    {
        float[] genislikler = _rapor.Sutunlar
            .Select((s, i) => _rapor.Satirlar.Select(r => r[i]).Append(s.Baslik)
                .Max(m => g.MeasureString(m, KalinYazi).Width) + 12)
            .Select(w => Math.Min(w, sayfaGenisligi * 0.4f))
            .ToArray();
        float oran = sayfaGenisligi / genislikler.Sum();
        return genislikler.Select(w => w * oran).ToArray();
    }
}
