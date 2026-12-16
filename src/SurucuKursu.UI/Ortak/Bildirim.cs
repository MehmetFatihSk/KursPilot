using System.Diagnostics;
using SurucuKursu.Business.Eposta;
using SurucuKursu.Business.Services;

namespace SurucuKursu.UI.Ortak;

/// <summary>Kod gönderildikten sonra kullanıcıya gösterilen bilgi.</summary>
public static class Bildirim
{
    /// <summary>Doğrulama kodunun gönderildiğini bildirir; test modundaysa e-postanın yazıldığı klasör de gösterilir.</summary>
    public static void KodGonderildi(KodGonderimSonucu sonuc, string? onEk = null)
    {
        string metin = (onEk is null ? "" : onEk + "\n\n") +
                       $"{sonuc.Eposta} adresine 6 haneli doğrulama kodu gönderildi.\n" +
                       "Kullanıcı, giriş ekranındaki \"Doğrulama kodum var\" bağlantısıyla şifresini belirleyebilir.";

        if (sonuc.GercekGonderim)
        {
            Mesaj.Bilgi(metin);
            return;
        }

        // Test modu: e-posta gerçekten gitmedi, klasöre yazıldı
        if (Mesaj.Onay(metin + "\n\n" +
                       "Not: E-posta ayarları yapılmadığı için uygulama TEST MODUNDA.\n" +
                       $"E-posta gönderilmedi, şu klasöre yazıldı:\n{EpostaAyarlari.TestKlasoru}\n\n" +
                       "Klasörü açmak ister misiniz?"))
            KlasoruAc();
    }

    /// <summary>Test modundaki e-postaların yazıldığı klasörü Dosya Gezgini'nde açar.</summary>
    public static void KlasoruAc()
    {
        Directory.CreateDirectory(EpostaAyarlari.TestKlasoru);
        Process.Start(new ProcessStartInfo("explorer.exe", EpostaAyarlari.TestKlasoru) { UseShellExecute = true });
    }
}
