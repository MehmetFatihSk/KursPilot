namespace SurucuKursu.Business.Eposta;

/// <summary>Ayarlara göre doğru e-posta servisini seçer (Factory deseni).</summary>
public static class EpostaFabrikasi
{
    public static IEpostaServisi Olustur()
    {
        EpostaAyarlari ayarlar = EpostaAyarlari.Oku();
        return ayarlar.Yapilandirildi
            ? new SmtpEpostaServisi(ayarlar)
            : new KlasoreYazanEpostaServisi();
    }
}
