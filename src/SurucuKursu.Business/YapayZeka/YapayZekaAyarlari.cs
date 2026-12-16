using System.Globalization;
using SurucuKursu.DataAccess;

namespace SurucuKursu.Business.YapayZeka;

/// <summary>
/// appsettings.json içindeki "YapayZeka" bölümü. API anahtarı yalnızca bu (repoda olmayan) dosyada durur.
/// </summary>
public sealed class YapayZekaAyarlari
{
    public const string VarsayilanModel = "gemini-3.5-flash-lite";

    /// <summary>
    /// appsettings.json'da anahtar yoksa bu kullanıcı ortam değişkenine bakılır.
    /// Böylece anahtar proje klasörünün dışında (Windows kullanıcı ayarlarında) tutulabilir.
    /// </summary>
    public const string AnahtarOrtamDegiskeni = "KURSPILOT_GEMINI_ANAHTARI";

    public string ApiAnahtari { get; init; } = string.Empty;
    public string Model { get; init; } = VarsayilanModel;

    /// <summary>Tek yanıtın en fazla uzunluğu (token). Kotayı korumak için düşük tutulur.</summary>
    public int MaksimumYanitToken { get; init; } = 1024;

    /// <summary>0 = tutarlı/kararlı, 1 = yaratıcı. Bilgi veren bir asistan için düşük tutulur.</summary>
    public double Sicaklik { get; init; } = 0.3;

    /// <summary>Bir sohbet penceresinde sorulabilecek en fazla soru (kotayı korur).</summary>
    public int OturumSoruLimiti { get; init; } = 20;

    /// <summary>Tek bir sorunun en fazla karakter sayısı.</summary>
    public int MaksimumSoruUzunlugu { get; init; } = 400;

    public bool Yapilandirildi => !string.IsNullOrWhiteSpace(ApiAnahtari);

    /// <summary>Yapay zekâ ayarları appsettings.json dosyasından okunur; anahtar yoksa ortam değişkenine bakılır.</summary>
    public static YapayZekaAyarlari Oku()
    {
        var bolum = BaglantiAyarlari.Yapilandirma().GetSection("YapayZeka");

        // Önce appsettings.json, anahtar orada yoksa ortam değişkeni okunur
        string? anahtar = bolum["ApiAnahtari"];
        if (string.IsNullOrWhiteSpace(anahtar))
            anahtar = Environment.GetEnvironmentVariable(AnahtarOrtamDegiskeni);

        return new YapayZekaAyarlari
        {
            ApiAnahtari = anahtar?.Trim() ?? string.Empty,
            Model = string.IsNullOrWhiteSpace(bolum["Model"]) ? VarsayilanModel : bolum["Model"]!.Trim(),
            MaksimumYanitToken = TamSayi(bolum["MaksimumYanitToken"], 1024),
            Sicaklik = double.TryParse(bolum["Sicaklik"], NumberStyles.Float, CultureInfo.InvariantCulture, out double s) ? s : 0.3,
            OturumSoruLimiti = TamSayi(bolum["OturumSoruLimiti"], 20),
            MaksimumSoruUzunlugu = TamSayi(bolum["MaksimumSoruUzunlugu"], 400)
        };
    }

    /// <summary>Ayardaki değer geçerli bir pozitif sayı değilse varsayılan değer kullanılır.</summary>
    private static int TamSayi(string? deger, int varsayilan) =>
        int.TryParse(deger, out int sonuc) && sonuc > 0 ? sonuc : varsayilan;
}
