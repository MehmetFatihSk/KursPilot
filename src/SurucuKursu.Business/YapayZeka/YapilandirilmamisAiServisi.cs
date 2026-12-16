namespace SurucuKursu.Business.YapayZeka;

/// <summary>
/// API anahtarı girilmemişse kullanılan yer tutucu (Null Object deseni).
/// Uygulama çökmez; yapay zekâ özelliği kullanılmak istendiğinde açıklayıcı bir mesaj verir.
/// </summary>
public sealed class YapilandirilmamisAiServisi : IAiServisi
{
    public string SaglayiciAdi => "Yapılandırılmamış";

    /// <summary>Yanıt üretilmez; API anahtarının tanımlanması gerektiğini anlatan hata fırlatılır.</summary>
    public Task<string> YanitUretAsync(string sistemTalimati, IReadOnlyList<SohbetMesaji> mesajlar,
                                       CancellationToken iptal = default) =>
        throw new YapayZekaException(
            "Yapay zekâ özelliği için API anahtarı tanımlanmamış. " +
            "appsettings.json dosyasındaki 'YapayZeka:ApiAnahtari' alanını doldurun.");
}
