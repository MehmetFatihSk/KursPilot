using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace SurucuKursu.Business.YapayZeka;

/// <summary>
/// Google Gemini REST API istemcisi (models.generateContent).
/// HttpClient ile doğrudan çağrılır; ek bir SDK gerekmez.
/// </summary>
public sealed class GeminiAiServisi : IAiServisi
{
    // HttpClient uygulama boyunca tek örnek olarak kullanılmalıdır (soket tükenmesini önler)
    private static readonly HttpClient Http = new()
    {
        BaseAddress = new Uri("https://generativelanguage.googleapis.com/v1beta/"),
        Timeout = TimeSpan.FromSeconds(45)
    };

    private readonly YapayZekaAyarlari _ayarlar;

    /// <summary>API anahtarı tanımlı değilse servis oluşturulmaz.</summary>
    public GeminiAiServisi(YapayZekaAyarlari ayarlar)
    {
        if (!ayarlar.Yapilandirildi)
            throw new ArgumentException("Gemini API anahtarı tanımlı değil.", nameof(ayarlar));
        _ayarlar = ayarlar;
    }

    public string SaglayiciAdi => $"Google Gemini ({_ayarlar.Model})";

    /// <summary>Sistem talimatı ve sohbet geçmişi Gemini API'sine gönderilir, gelen yanıt metni döndürülür.</summary>
    public async Task<string> YanitUretAsync(string sistemTalimati, IReadOnlyList<SohbetMesaji> mesajlar,
                                             CancellationToken iptal = default)
    {
        var govde = new
        {
            systemInstruction = new { parts = new[] { new { text = sistemTalimati } } },
            contents = mesajlar.Select(m => new
            {
                role = m.Rol == MesajRolu.Kullanici ? "user" : "model",
                parts = new[] { new { text = m.Metin } }
            }),
            generationConfig = new
            {
                maxOutputTokens = _ayarlar.MaksimumYanitToken,
                temperature = _ayarlar.Sicaklik
            }
        };

        using var istek = new HttpRequestMessage(HttpMethod.Post, $"models/{_ayarlar.Model}:generateContent")
        {
            Content = JsonContent.Create(govde)
        };
        // Anahtar, loglarda görünmemesi için URL yerine istek başlığında gönderilir
        istek.Headers.Add("x-goog-api-key", _ayarlar.ApiAnahtari);

        HttpResponseMessage yanit;
        try
        {
            yanit = await Http.SendAsync(istek, iptal);
        }
        catch (TaskCanceledException) when (!iptal.IsCancellationRequested)
        {
            throw new YapayZekaException("Yapay zekâ servisi zamanında yanıt vermedi. Lütfen tekrar deneyin.");
        }
        catch (HttpRequestException ex)
        {
            throw new YapayZekaException("Yapay zekâ servisine bağlanılamadı. İnternet bağlantınızı kontrol edin.", ex);
        }

        using (yanit)
        {
            string json = await yanit.Content.ReadAsStringAsync(iptal);

            if (!yanit.IsSuccessStatusCode)
                throw HatayiCevir(yanit.StatusCode, json);

            return MetniAyikla(json);
        }
    }

    /// <summary>Gemini'nin JSON yanıtından yanıt metni çıkarılır; güvenlik filtresine takılan yanıtlar hata olarak bildirilir.</summary>
    private static string MetniAyikla(string json)
    {
        using JsonDocument belge = JsonDocument.Parse(json);
        JsonElement kok = belge.RootElement;

        if (kok.TryGetProperty("promptFeedback", out JsonElement geriBildirim) &&
            geriBildirim.TryGetProperty("blockReason", out _))
            throw new YapayZekaException("Mesaj, yapay zekânın güvenlik filtresine takıldı. Lütfen farklı ifade edin.");

        if (!kok.TryGetProperty("candidates", out JsonElement adaylar) || adaylar.GetArrayLength() == 0)
            throw new YapayZekaException("Yapay zekâ bir yanıt üretmedi. Lütfen tekrar deneyin.");

        JsonElement aday = adaylar[0];
        var metin = new StringBuilder();

        if (aday.TryGetProperty("content", out JsonElement icerik) &&
            icerik.TryGetProperty("parts", out JsonElement parcalar))
        {
            foreach (JsonElement parca in parcalar.EnumerateArray())
            {
                // Modelin "düşünme" parçaları kullanıcıya gösterilmez
                bool dusunce = parca.TryGetProperty("thought", out JsonElement d) && d.ValueKind == JsonValueKind.True;
                if (!dusunce && parca.TryGetProperty("text", out JsonElement t))
                    metin.Append(t.GetString());
            }
        }

        string sonuc = metin.ToString().Trim();
        string? bitisNedeni = aday.TryGetProperty("finishReason", out JsonElement f) ? f.GetString() : null;

        if (sonuc.Length == 0)
            throw new YapayZekaException(bitisNedeni == "SAFETY"
                ? "Yanıt, yapay zekânın güvenlik filtresine takıldı."
                : "Yapay zekâ boş bir yanıt döndürdü. Lütfen tekrar deneyin.");

        if (bitisNedeni == "MAX_TOKENS")
            sonuc += "\n\n(Yanıt uzunluk sınırına ulaştığı için kısaltıldı.)";

        return sonuc;
    }

    /// <summary>API'den gelen hata kodları kullanıcının anlayacağı Türkçe mesajlara çevrilir.</summary>
    private static YapayZekaException HatayiCevir(HttpStatusCode kod, string json) => kod switch
    {
        HttpStatusCode.BadRequest when json.Contains("API_KEY_INVALID") =>
            new("Gemini API anahtarı geçersiz. appsettings.json dosyasındaki anahtarı kontrol edin."),
        HttpStatusCode.BadRequest =>
            new("Yapay zekâ isteği reddedildi. appsettings.json içindeki model adını kontrol edin."),
        HttpStatusCode.Forbidden =>
            new("API anahtarının bu modeli kullanma izni yok."),
        HttpStatusCode.NotFound =>
            new("Belirtilen Gemini modeli bulunamadı. appsettings.json içindeki model adını kontrol edin."),
        HttpStatusCode.TooManyRequests =>
            new("Ücretsiz kullanım kotası şu an dolu. Bir dakika bekleyip tekrar deneyin; " +
                "günlük kota dolduysa ertesi gün yenilenir."),
        >= HttpStatusCode.InternalServerError =>
            new("Yapay zekâ servisi şu an yanıt veremiyor. Biraz sonra tekrar deneyin."),
        _ => new($"Yapay zekâ servisi beklenmeyen bir hata döndürdü ({(int)kod}).")
    };
}
