using SurucuKursu.Business.Common;

namespace SurucuKursu.Business.YapayZeka;

/// <summary>
/// Ayarlara göre doğru IAiServisi'ni seçer ve asistanları oluşturur (Factory deseni).
/// Arayüz hangi sağlayıcının kullanıldığını bilmez. Asistanlar yalnızca yetkili rollere verilir.
/// </summary>
public static class YapayZekaFabrikasi
{
    public static TrafikAsistani TrafikAsistaniOlustur(Oturum oturum)
    {
        oturum.YetkiGerekli(Yetki.AiTrafikAsistani);
        YapayZekaAyarlari ayarlar = YapayZekaAyarlari.Oku();
        return new TrafikAsistani(ServisOlustur(ayarlar), ayarlar.OturumSoruLimiti, ayarlar.MaksimumSoruUzunlugu);
    }

    public static KursiyerDegerlendirici KursiyerDegerlendiriciOlustur(Oturum oturum)
    {
        oturum.YetkiGerekli(Yetki.AiKursiyerDegerlendirme);
        return new KursiyerDegerlendirici(ServisOlustur(YapayZekaAyarlari.Oku()), oturum);
    }

    private static IAiServisi ServisOlustur(YapayZekaAyarlari ayarlar) =>
        ayarlar.Yapilandirildi
            ? new GeminiAiServisi(ayarlar)
            : new YapilandirilmamisAiServisi();
}
