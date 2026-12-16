using SurucuKursu.Business.Common;
using SurucuKursu.Business.Eposta;
using SurucuKursu.Business.YapayZeka;
using SurucuKursu.Entities.Common;

namespace SurucuKursu.UI.Ortak;

/// <summary>
/// Kullanıcıya gösterilen tüm mesajlar buradan geçer ve uygulamanın kendi mesaj kutusuyla (MesajKutusu) gösterilir.
/// DevExpress'e geçildiğinde yalnızca bu sınıfta XtraMessageBox kullanılması yeterlidir.
/// </summary>
public static class Mesaj
{
    /// <summary>Bilgi mesajı gösterir.</summary>
    public static void Bilgi(string metin) => Goster(metin, MesajTuru.Bilgi);

    /// <summary>Uyarı mesajı gösterir.</summary>
    public static void Uyari(string metin) => Goster(metin, MesajTuru.Uyari);

    /// <summary>Evet/Hayır sorusu sorar; Evet seçilirse true döner.</summary>
    public static bool Onay(string soru) => Goster(soru, MesajTuru.Onay) == DialogResult.OK;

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
                Goster("İşlem tamamlanamadı.\n" + ex.Message, MesajTuru.Hata);
                break;
        }
    }

    /// <summary>Mesaj kutusunu o an etkin pencerenin ortasında açar; etkin pencere yoksa ekranın ortasında.</summary>
    private static DialogResult Goster(string metin, MesajTuru tur)
    {
        using var kutu = new MesajKutusu(metin, tur);
        Form? sahip = Form.ActiveForm;
        if (sahip is null)
            return kutu.ShowDialog();

        kutu.StartPosition = FormStartPosition.CenterParent;
        return kutu.ShowDialog(sahip);
    }
}
