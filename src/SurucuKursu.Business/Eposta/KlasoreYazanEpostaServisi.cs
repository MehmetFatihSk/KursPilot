using System.Text;

namespace SurucuKursu.Business.Eposta;

/// <summary>
/// E-posta ayarları yapılmamışken kullanılan test servisi: e-postayı göndermez,
/// %LOCALAPPDATA%\KursPilot\Postalar klasörüne metin dosyası (ve tasarımlı e-postalar için .html) olarak yazar.
/// Böylece uygulama internet ve hesap olmadan da denenebilir (Null Object benzeri yaklaşım).
/// </summary>
public sealed class KlasoreYazanEpostaServisi : IEpostaServisi
{
    public string SaglayiciAdi => "Test modu (e-postalar klasöre yazılıyor)";

    public bool GercekGonderim => false;

    /// <summary>E-posta gönderilmez; tarih ve alıcı adıyla isimlendirilen bir dosyaya yazılır.</summary>
    public void Gonder(EpostaMesaji mesaj)
    {
        try
        {
            Directory.CreateDirectory(EpostaAyarlari.TestKlasoru);
            string ad = $"{DateTime.Now:yyyyMMdd_HHmmss_fff}_{Guvenli(mesaj.Alici)}.txt";
            string yol = Path.Combine(EpostaAyarlari.TestKlasoru, ad);

            File.WriteAllText(yol,
                $"Kime : {mesaj.Alici}\r\nKonu : {mesaj.Konu}\r\nTarih: {DateTime.Now:dd.MM.yyyy HH:mm}\r\n\r\n{mesaj.Govde}",
                Encoding.UTF8);

            // Tasarımlı e-posta, tarayıcıda açılıp görülebilsin diye ayrıca .html olarak yazılır;
            // gömülü logo, dosyanın içine veri olarak konur
            if (mesaj.Html is not null)
            {
                string logo = "data:image/png;base64," + Convert.ToBase64String(EpostaSablonu.Logo());
                File.WriteAllText(Path.ChangeExtension(yol, ".html"),
                                  mesaj.Html.Replace("cid:" + EpostaSablonu.LogoKimligi, logo), Encoding.UTF8);
            }
        }
        catch (IOException ex)
        {
            throw new EpostaException("Test e-postası klasöre yazılamadı.", ex);
        }
    }

    /// <summary>Dosya adında kullanılamayan karakterler alt çizgiyle değiştirilir.</summary>
    private static string Guvenli(string metin) =>
        new(metin.Select(c => char.IsLetterOrDigit(c) || c is '.' or '-' ? c : '_').ToArray());
}
