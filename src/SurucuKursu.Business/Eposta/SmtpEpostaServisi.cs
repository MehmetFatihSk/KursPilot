using System.Net;
using System.Net.Mail;
using System.Text;

namespace SurucuKursu.Business.Eposta;

/// <summary>
/// SMTP ile gerçek e-posta gönderir (Gmail: smtp.gmail.com, 587, STARTTLS).
/// Gmail'de 2 adımlı doğrulama açılıp bir "uygulama şifresi" oluşturulmalıdır; normal Gmail şifresi çalışmaz.
/// </summary>
public sealed class SmtpEpostaServisi : IEpostaServisi
{
    private readonly EpostaAyarlari _ayarlar;

    /// <summary>Gönderen hesap bilgileri eksikse servis oluşturulmaz.</summary>
    public SmtpEpostaServisi(EpostaAyarlari ayarlar)
    {
        if (!ayarlar.Yapilandirildi)
            throw new ArgumentException("SMTP ayarları eksik.", nameof(ayarlar));
        _ayarlar = ayarlar;
    }

    public string SaglayiciAdi => $"E-posta ({_ayarlar.KullaniciAdi})";

    public bool GercekGonderim => true;

    /// <summary>E-posta hazırlanır ve SMTP sunucusu üzerinden gönderilir; hatalar anlaşılır mesajlara çevrilir.</summary>
    public void Gonder(EpostaMesaji mesaj)
    {
        using var eposta = new MailMessage
        {
            From = new MailAddress(_ayarlar.KullaniciAdi, _ayarlar.GonderenAdi, Encoding.UTF8),
            Subject = mesaj.Konu,
            Body = mesaj.Html is null ? mesaj.Govde : "",   // tasarımlı e-postada gövde, görünümlerden gelir
            SubjectEncoding = Encoding.UTF8,
            BodyEncoding = Encoding.UTF8,
            IsBodyHtml = false
        };
        eposta.To.Add(mesaj.Alici);
        if (mesaj.Html is not null)
            TasarimliGovdeEkle(eposta, mesaj.Govde, mesaj.Html);

        using var istemci = new SmtpClient(_ayarlar.SmtpSunucu, _ayarlar.Port)
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(_ayarlar.KullaniciAdi, _ayarlar.Sifre),
            Timeout = 20_000
        };

        try
        {
            istemci.Send(eposta);
        }
        catch (SmtpException ex) when (ex.StatusCode is SmtpStatusCode.MustIssueStartTlsFirst or SmtpStatusCode.ClientNotPermitted
                                       || ex.Message.Contains("Authentication", StringComparison.OrdinalIgnoreCase)
                                       || ex.Message.Contains("5.7.", StringComparison.Ordinal))
        {
            throw new EpostaException(
                "E-posta hesabına giriş yapılamadı. Gmail kullanıyorsanız 'uygulama şifresi' gerekir " +
                "(normal Gmail şifresi çalışmaz).", ex);
        }
        catch (SmtpException ex)
        {
            throw new EpostaException("E-posta gönderilemedi. İnternet bağlantısını ve e-posta ayarlarını kontrol edin.", ex);
        }
        catch (FormatException ex)
        {
            throw new EpostaException("E-posta adresi geçersiz.", ex);
        }
    }

    /// <summary>
    /// E-postaya iki görünüm eklenir: düz metin (yedek) ve HTML. E-posta programı gösterebildiği en iyisini seçer.
    /// Logo, dış bağlantı yerine e-postanın içine gömülür; böylece internetten resim indirmeyi kapatan
    /// programlarda da görünür. HTML'deki "cid:" adresi bu gömülü görsele işaret eder.
    /// </summary>
    private static void TasarimliGovdeEkle(MailMessage eposta, string duzMetin, string htmlMetin)
    {
        eposta.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(duzMetin, Encoding.UTF8, "text/plain"));

        AlternateView html = AlternateView.CreateAlternateViewFromString(htmlMetin, Encoding.UTF8, "text/html");
        var logo = new LinkedResource(new MemoryStream(EpostaSablonu.Logo()), "image/png")
        {
            ContentId = EpostaSablonu.LogoKimligi,
            TransferEncoding = System.Net.Mime.TransferEncoding.Base64
        };
        html.LinkedResources.Add(logo);
        eposta.AlternateViews.Add(html);
    }
}
