namespace SurucuKursu.Business.Eposta;

/// <summary>Ayarlara göre doğru e-posta servisini seçer (Factory deseni).</summary>
public static class EpostaFabrikasi
{
    /// <summary>Ayarlar doluysa gerçek gönderim (SMTP), değilse test modu (klasöre yazma) servisi döner.</summary>
    public static IEpostaServisi Olustur()
    {
        EpostaAyarlari ayarlar = EpostaAyarlari.Oku();
        return ayarlar.Yapilandirildi
            ? new SmtpEpostaServisi(ayarlar)
            : new KlasoreYazanEpostaServisi();
    }
}
