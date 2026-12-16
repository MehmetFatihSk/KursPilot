using Microsoft.Extensions.Configuration;

namespace SurucuKursu.DataAccess;

/// <summary>
/// Uygulama ayarlarını (bağlantı dizesi, API anahtarı) kodun içine yazmak yerine
/// appsettings.json dosyasından okur. appsettings.json .gitignore ile repodan hariç tutulur;
/// repoda yalnızca appsettings.example.json şablonu bulunur.
/// </summary>
public static class BaglantiAyarlari
{
    private const string DosyaAdi = "appsettings.json";

    /// <summary>
    /// SQLite veritabanı dosyasının varsayılan yeri: %LOCALAPPDATA%\KursPilot\kurspilot.db
    /// Uygulama ve migration komutlarının aynı dosyayı kullanması için sabit bir klasör seçilmiştir.
    /// </summary>
    public static string VarsayilanVeritabaniYolu =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                     "KursPilot", "kurspilot.db");

    /// <summary>
    /// appsettings.json'ı okur. Dosya yoksa boş ayarlarla devam edilir
    /// (veritabanı varsayılan yerde açılır, yapay zekâ "yapılandırılmamış" olur).
    /// </summary>
    public static IConfiguration Yapilandirma()
    {
        var builder = new ConfigurationBuilder();

        string? yol = AdayYollar().FirstOrDefault(File.Exists);
        if (yol is not null)
            builder.AddJsonFile(yol, optional: true);

        return builder.Build();
    }

    /// <summary>Veritabanı bağlantı dizesini verir; ayarda yoksa varsayılan dosya yolu kullanılır.</summary>
    public static string BaglantiDizesi()
    {
        string? ayar = Yapilandirma().GetConnectionString("SurucuKursuDb");
        if (!string.IsNullOrWhiteSpace(ayar))
            return ayar;

        Directory.CreateDirectory(Path.GetDirectoryName(VarsayilanVeritabaniYolu)!);
        return $"Data Source={VarsayilanVeritabaniYolu}";
    }

    // Uygulama çalışırken dosya exe'nin yanındadır; migration komutları
    // çalıştırılırken ise solution ya da UI klasöründen okunur.
    private static IEnumerable<string> AdayYollar()
    {
        yield return Path.Combine(AppContext.BaseDirectory, DosyaAdi);
        yield return Path.Combine(Directory.GetCurrentDirectory(), DosyaAdi);
        yield return Path.Combine(Directory.GetCurrentDirectory(), "src", "SurucuKursu.UI", DosyaAdi);
    }
}
