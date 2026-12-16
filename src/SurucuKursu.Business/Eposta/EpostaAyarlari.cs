using Microsoft.Extensions.Configuration;
using SurucuKursu.DataAccess;

namespace SurucuKursu.Business.Eposta;

/// <summary>
/// appsettings.json içindeki "Eposta" bölümü. SMTP şifresi (Gmail "uygulama şifresi") gizlidir:
/// appsettings.json'da boşsa KURSPILOT_SMTP_SIFRE kullanıcı ortam değişkeninden okunur.
/// </summary>
public sealed class EpostaAyarlari
{
    public const string SifreOrtamDegiskeni = "KURSPILOT_SMTP_SIFRE";

    public string SmtpSunucu { get; init; } = "smtp.gmail.com";
    public int Port { get; init; } = 587;

    /// <summary>Gönderen hesap (ör. kurs adına açılmış Gmail adresi).</summary>
    public string KullaniciAdi { get; init; } = string.Empty;
    public string Sifre { get; init; } = string.Empty;
    public string GonderenAdi { get; init; } = "KursPilot Sürücü Kursu";

    /// <summary>Test modunda e-postaların yazıldığı klasör.</summary>
    public static string TestKlasoru =>
        Path.Combine(Path.GetDirectoryName(BaglantiAyarlari.VarsayilanVeritabaniYolu)!, "Postalar");

    public bool Yapilandirildi => !string.IsNullOrWhiteSpace(KullaniciAdi) && !string.IsNullOrWhiteSpace(Sifre);

    /// <summary>E-posta ayarları appsettings.json dosyasından okunur; şifre yoksa ortam değişkenine bakılır.</summary>
    public static EpostaAyarlari Oku()
    {
        IConfigurationSection bolum = BaglantiAyarlari.Yapilandirma().GetSection("Eposta");

        string? sifre = bolum["Sifre"];
        if (string.IsNullOrWhiteSpace(sifre))
            sifre = Environment.GetEnvironmentVariable(SifreOrtamDegiskeni);

        return new EpostaAyarlari
        {
            SmtpSunucu = string.IsNullOrWhiteSpace(bolum["SmtpSunucu"]) ? "smtp.gmail.com" : bolum["SmtpSunucu"]!.Trim(),
            Port = int.TryParse(bolum["Port"], out int port) && port > 0 ? port : 587,
            KullaniciAdi = bolum["KullaniciAdi"]?.Trim() ?? string.Empty,
            // Gmail uygulama şifresi "abcd efgh ijkl mnop" biçiminde gösterilir; boşluklar atılır
            Sifre = (sifre ?? string.Empty).Replace(" ", ""),
            GonderenAdi = string.IsNullOrWhiteSpace(bolum["GonderenAdi"]) ? "KursPilot Sürücü Kursu" : bolum["GonderenAdi"]!.Trim()
        };
    }
}
