using SurucuKursu.Business.Common;
using SurucuKursu.Business.Eposta;
using SurucuKursu.Business.YapayZeka;
using SurucuKursu.Entities.Common;

namespace SurucuKursu.UI.Ortak;

/// <summary>
/// Kullanıcıya gösterilen tüm mesaj kutuları buradan geçer.
/// DevExpress'e geçildiğinde yalnızca bu sınıfta MessageBox yerine XtraMessageBox kullanılır.
/// </summary>
public static class Mesaj
{
    private const string Baslik = "KursPilot";

    public static void Bilgi(string metin) =>
        MessageBox.Show(metin, Baslik, MessageBoxButtons.OK, MessageBoxIcon.Information);

    public static void Uyari(string metin) =>
        MessageBox.Show(metin, Baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning);

    public static bool Onay(string soru) =>
        MessageBox.Show(soru, Baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

    /// <summary>
    /// Yakalanan istisnayı türüne göre gösterir. Uygulamanın fırlattığı istisnaların mesajları
    /// kullanıcıya yöneliktir ve uyarı olarak gösterilir; beklenmeyen hatalar hata olarak gösterilir.
    /// </summary>
    public static void Hata(Exception ex)
    {
        switch (ex)
        {
            case DogrulamaException:
            case IsKuraliException:      // YetkisizIslemException da bundan türer
            case YapayZekaException:
            case EpostaException:
                Uyari(ex.Message);
                break;
            default:
                MessageBox.Show($"Beklenmeyen bir hata oluştu:\n{ex.Message}", Baslik,
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
                break;
        }
    }
}
