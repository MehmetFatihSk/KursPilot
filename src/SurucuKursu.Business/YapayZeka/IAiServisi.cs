namespace SurucuKursu.Business.YapayZeka;

/// <summary>Sohbetteki mesajın kimden geldiği: kullanıcı veya asistan.</summary>
public enum MesajRolu
{
    Kullanici,
    Asistan
}

/// <summary>Sohbetteki tek bir mesaj (değiştirilemez kayıt tipi).</summary>
public record SohbetMesaji(MesajRolu Rol, string Metin);

/// <summary>
/// Yapay zekâ sağlayıcısından bağımsız sözleşme.
/// Uygulamanın geri kalanı yalnızca bu arayüzü bilir; Gemini yerine başka bir sağlayıcıya
/// (Claude, OpenAI, Ollama) geçmek için yalnızca yeni bir sınıf yazmak yeterlidir.
/// </summary>
public interface IAiServisi
{
    /// <summary>Arayüzde gösterilecek sağlayıcı adı (ör. "Google Gemini").</summary>
    string SaglayiciAdi { get; }

    /// <param name="sistemTalimati">Modelin rolünü ve kurallarını belirleyen talimat.</param>
    /// <param name="mesajlar">Sohbet geçmişi; son mesaj kullanıcının yeni sorusudur.</param>
    Task<string> YanitUretAsync(string sistemTalimati, IReadOnlyList<SohbetMesaji> mesajlar,
                                CancellationToken iptal = default);
}
