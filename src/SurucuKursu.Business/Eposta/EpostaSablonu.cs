using System.Net;
using System.Text;

namespace SurucuKursu.Business.Eposta;

/// <summary>Bilgi tablosundaki bir satır (ör. "Kalan borç: 5.000,00 TL"). Vurgulu satır mavi ve kalın yazılır.</summary>
public sealed record EpostaBilgisi(string Etiket, string Deger, bool Vurgulu = false);

/// <summary>
/// Bir e-postanın içeriği. Görünümü bilmez; aynı içerik EpostaSablonu ile hem HTML hem düz metin olarak yazılır.
/// </summary>
public sealed record EpostaIcerigi(string Baslik, string Selam, IReadOnlyList<string> Paragraflar)
{
    /// <summary>Ortada büyük harflerle gösterilen doğrulama kodu (yoksa null).</summary>
    public string? Kod { get; init; }

    public IReadOnlyList<EpostaBilgisi> Bilgiler { get; init; } = Array.Empty<EpostaBilgisi>();

    /// <summary>Bilgilerin altında, gri yazıyla gösterilen not (ör. "Bu işlemi siz istemediyseniz...").</summary>
    public string? Not { get; init; }
}

/// <summary>
/// Uygulamanın tüm e-postalarının ortak görünümü: üstte lacivert bantta logo ve "KursPilot", altında beyaz
/// kartta başlık, metin, kod veya bilgi tablosu, en altta alt bilgi. Renkler uygulamadaki renklerle aynıdır.
///
/// E-posta programları (Gmail, Outlook, telefon uygulamaları) modern CSS'in çoğunu desteklemediği için
/// yerleşim tablolarla ve satır içi (inline) stillerle yapılır; genişlik en fazla 560 pikseldir ve
/// telefonda ekran genişliğine iner. HTML gösterilemeyen programlar için aynı içeriğin düz metni de üretilir.
/// </summary>
public static class EpostaSablonu
{
    /// <summary>Logonun e-postaya gömüldüğü görselin kimliği (HTML'de "cid:" ile kullanılır).</summary>
    public const string LogoKimligi = "kurspilot-logo";

    // Uygulamadaki renkler (UI katmanındaki Tema ile aynı değerler)
    private const string Lacivert = "#0F172A";
    private const string Mavi = "#2563EB";
    private const string AcikMavi = "#DBEAFE";
    private const string Zemin = "#F1F5F9";
    private const string Kenar = "#E2E8F0";
    private const string Yazi = "#0F172A";
    private const string SolukYazi = "#64748B";
    private const string AcikYazi = "#94A3B8";
    private const string YaziAilesi = "'Segoe UI', Roboto, Helvetica, Arial, sans-serif";

    /// <summary>Uygulamaya gömülü logo görseli (PNG).</summary>
    public static byte[] Logo()
    {
        using Stream akis = typeof(EpostaSablonu).Assembly.GetManifestResourceStream("SurucuKursu.Business.Eposta.logo.png")
            ?? throw new InvalidOperationException("E-posta logosu bulunamadı.");
        using var bellek = new MemoryStream();
        akis.CopyTo(bellek);
        return bellek.ToArray();
    }

    /// <summary>İçerikten hem HTML hem düz metin hâli üretilerek gönderilecek e-posta hazırlanır.</summary>
    public static EpostaMesaji Mesaj(string alici, string konu, EpostaIcerigi icerik) =>
        new(alici, konu, DuzMetin(icerik), Html(icerik));

    // ---------- HTML ----------

    /// <summary>E-postanın HTML hâli: üst bant, başlık, metin, kod kutusu, bilgi tablosu ve alt bilgi sırayla eklenir.</summary>
    public static string Html(EpostaIcerigi icerik)
    {
        var govde = new StringBuilder();
        govde.Append(Paragraf(icerik.Selam, $"font-size:16px;color:{Yazi};margin:0 0 12px 0;"));
        foreach (string p in icerik.Paragraflar)
            govde.Append(Paragraf(p, $"font-size:15px;line-height:24px;color:{Yazi};margin:0 0 12px 0;"));
        if (icerik.Kod is not null)
            govde.Append(KodKutusu(icerik.Kod));
        if (icerik.Bilgiler.Count > 0)
            govde.Append(BilgiTablosu(icerik.Bilgiler));
        if (icerik.Not is not null)
            govde.Append(Paragraf(icerik.Not, $"font-size:13px;line-height:20px;color:{SolukYazi};margin:20px 0 0 0;"));

        return $"""
            <!DOCTYPE html>
            <html lang="tr">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <meta name="color-scheme" content="light">
            <meta name="supported-color-schemes" content="light">
            <title>{Kodla(icerik.Baslik)}</title>
            </head>
            <body style="margin:0;padding:0;background-color:{Zemin};">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="background-color:{Zemin};">
            <tr><td align="center" style="padding:24px 12px;">
              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="max-width:560px;font-family:{YaziAilesi};">
                {UstBant()}
                <tr><td style="background-color:#FFFFFF;border:1px solid {Kenar};border-top:0;border-radius:0 0 12px 12px;padding:32px 28px;">
                  <h1 style="margin:0 0 20px 0;font-size:22px;line-height:30px;font-weight:600;color:{Yazi};">{Kodla(icerik.Baslik)}</h1>
                  {govde}
                </td></tr>
                {AltBilgi()}
              </table>
            </td></tr>
            </table>
            </body>
            </html>
            """;
    }

    /// <summary>Lacivert bant: solda logo, yanında "KursPilot" ve "Sürücü kursu yönetimi" (uygulamanın yan menüsündeki gibi).</summary>
    private static string UstBant() => $"""
        <tr><td style="background-color:{Lacivert};border-radius:12px 12px 0 0;padding:20px 28px;">
          <table role="presentation" cellpadding="0" cellspacing="0" border="0"><tr>
            <td style="vertical-align:middle;padding-right:14px;">
              <img src="cid:{LogoKimligi}" width="48" height="48" alt="KursPilot" style="display:block;border:0;width:48px;height:48px;">
            </td>
            <td style="vertical-align:middle;font-family:{YaziAilesi};">
              <div style="font-size:20px;line-height:24px;font-weight:600;color:#FFFFFF;">KursPilot</div>
              <div style="font-size:13px;line-height:18px;color:{AcikYazi};">Sürücü kursu yönetimi</div>
            </td>
          </tr></table>
        </td></tr>
        """;

    /// <summary>Doğrulama kodu: açık mavi kutuda, harfleri aralıklı ve büyük yazılır (kopyalanması ve okunması kolay).</summary>
    private static string KodKutusu(string kod) => $"""
        <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="margin:8px 0 20px 0;">
        <tr><td align="center" style="background-color:{AcikMavi};border-radius:10px;padding:20px 12px;">
          <div style="font-size:13px;color:{SolukYazi};margin-bottom:6px;">Doğrulama kodunuz</div>
          <div style="font-family:Consolas, 'Courier New', monospace;font-size:34px;line-height:40px;font-weight:700;letter-spacing:8px;color:{Mavi};">{Kodla(kod)}</div>
        </td></tr>
        </table>
        """;

    /// <summary>İki sütunlu bilgi tablosu: solda etiket, sağda değer; satırlar arasında ince çizgi.</summary>
    private static string BilgiTablosu(IReadOnlyList<EpostaBilgisi> bilgiler)
    {
        var satirlar = new StringBuilder();
        for (int i = 0; i < bilgiler.Count; i++)
        {
            EpostaBilgisi b = bilgiler[i];
            string cizgi = i < bilgiler.Count - 1 ? $"border-bottom:1px solid {Kenar};" : "";
            string degerStili = b.Vurgulu
                ? $"font-size:17px;font-weight:700;color:{Mavi};"
                : $"font-size:15px;font-weight:600;color:{Yazi};";
            satirlar.Append($"""
                <tr>
                  <td style="padding:12px 16px;{cizgi}font-size:14px;color:{SolukYazi};">{Kodla(b.Etiket)}</td>
                  <td align="right" style="padding:12px 16px;{cizgi}{degerStili}">{Kodla(b.Deger)}</td>
                </tr>
                """);
        }
        return $"""
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" border="0" style="margin:8px 0 4px 0;border:1px solid {Kenar};border-radius:10px;border-collapse:separate;">
            {satirlar}
            </table>
            """;
    }

    /// <summary>E-postanın en altındaki otomatik gönderim notu.</summary>
    private static string AltBilgi() => $"""
        <tr><td align="center" style="padding:20px 12px;font-family:{YaziAilesi};font-size:12px;line-height:18px;color:{AcikYazi};">
          Bu e-posta KursPilot Sürücü Kursu tarafından otomatik olarak gönderilmiştir.<br>Lütfen bu e-postayı yanıtlamayın.
        </td></tr>
        """;

    /// <summary>Metni, verilen stille bir HTML paragrafı olarak yazar.</summary>
    private static string Paragraf(string metin, string stil) => $"<p style=\"{stil}\">{Kodla(metin)}</p>";

    /// <summary>Metindeki özel karakterler (&lt;, &amp; ...) HTML'e güvenli biçimde yazılır.</summary>
    private static string Kodla(string metin) => WebUtility.HtmlEncode(metin);

    // ---------- Düz metin ----------

    /// <summary>HTML gösteremeyen e-posta programları için aynı içeriğin düz metin hâli.</summary>
    public static string DuzMetin(EpostaIcerigi icerik)
    {
        var sb = new StringBuilder();
        sb.Append(icerik.Selam).Append("\r\n\r\n");
        foreach (string p in icerik.Paragraflar)
            sb.Append(p).Append("\r\n\r\n");
        if (icerik.Kod is not null)
            sb.Append($"Doğrulama kodunuz: {icerik.Kod}\r\n\r\n");

        int genislik = icerik.Bilgiler.Count == 0 ? 0 : icerik.Bilgiler.Max(b => b.Etiket.Length);
        foreach (EpostaBilgisi b in icerik.Bilgiler)
            sb.Append($"{b.Etiket.PadRight(genislik)} : {b.Deger}\r\n");
        if (icerik.Bilgiler.Count > 0)
            sb.Append("\r\n");

        if (icerik.Not is not null)
            sb.Append(icerik.Not).Append("\r\n\r\n");
        sb.Append("KursPilot Sürücü Kursu");
        return sb.ToString();
    }
}
