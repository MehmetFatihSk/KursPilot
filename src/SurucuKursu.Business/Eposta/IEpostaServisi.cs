namespace SurucuKursu.Business.Eposta;

/// <summary>
/// Gönderilecek e-posta. Govde düz metindir; Html verilirse e-posta tasarımlı (HTML) gönderilir ve
/// düz metin, HTML gösteremeyen programlar için yedek olarak eklenir. İçerik EpostaSablonu ile hazırlanır.
/// </summary>
public sealed record EpostaMesaji(string Alici, string Konu, string Govde, string? Html = null);

/// <summary>
/// E-posta gönderen servislerin ortak arayüzü. Uygulama hangi yöntemle gönderildiğini bilmez:
/// ayarlar doluysa SMTP (Gmail), değilse test için klasöre yazan servis kullanılır.
/// </summary>
public interface IEpostaServisi
{
    /// <summary>Kullanıcıya gösterilecek açıklama (ör. "Gmail (kurs@gmail.com)" veya "Test modu").</summary>
    string SaglayiciAdi { get; }

    /// <summary>E-postalar gerçekten gönderiliyor mu? (Test modunda false.)</summary>
    bool GercekGonderim { get; }

    void Gonder(EpostaMesaji mesaj);
}

/// <summary>E-posta gönderilemediğinde fırlatılır; mesajı kullanıcıya gösterilecek şekilde yazılır.</summary>
public class EpostaException : Exception
{
    public EpostaException(string mesaj, Exception? icHata = null) : base(mesaj, icHata)
    {
    }
}
