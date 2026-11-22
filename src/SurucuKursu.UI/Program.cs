using SurucuKursu.Business;

namespace SurucuKursu.UI;

internal static class Program
{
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
            MessageBox.Show($"Veritabanı hazırlanamadı:\n{ex.Message}", "KursPilot",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        Application.Run(new AnaForm());
    }
}
