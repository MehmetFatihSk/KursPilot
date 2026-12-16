using SurucuKursu.Business;
using SurucuKursu.UI.Formlar;
using SurucuKursu.UI.Ortak;

namespace SurucuKursu.UI;

/// <summary>Uygulamanın başlangıç noktası.</summary>
internal static class Program
{
    /// <summary>Veritabanı hazırlanır, gerekirse ilk yönetici oluşturulur, giriş ekranı açılır; oturum kapatılırsa giriş ekranına dönülür.</summary>
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        try
        {
            // Veritabanı yoksa oluşturulur, boşsa örnek veriler yüklenir
            Servisler.VeritabaniniHazirla();
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
            return;
        }

        // İlk açılış: hiç kullanıcı yoksa önce ilk yönetici oluşturulur
        if (!IlkKurulumuTamamla())
            return;

        // Giriş ve ana form döngüsü: "Oturumu Kapat" seçilirse giriş ekranı yeniden açılır
        while (true)
        {
            using var giris = new GirisForm();
            if (giris.ShowDialog() != DialogResult.OK || giris.Oturum is null)
                return;

            using var anaForm = new AnaForm(giris.Oturum);
            Application.Run(anaForm);

            if (!anaForm.OturumKapatildi)
                return;
        }
    }

    /// <summary>Kullanıcı varsa hiçbir şey yapmaz; yoksa ilk yönetici ekranını gösterir.</summary>
    private static bool IlkKurulumuTamamla()
    {
        using (var servisler = new Servisler())
        {
            if (!servisler.Kullanici.HicKullaniciYokMu())
                return true;
        }

        using var form = new IlkYoneticiForm();
        if (form.ShowDialog() != DialogResult.OK)
            return false;

        Mesaj.Bilgi($"Yönetici hesabı oluşturuldu: {form.OlusturulanKullaniciAdi}\nŞimdi bu hesapla giriş yapabilirsiniz.");
        return true;
    }
}
