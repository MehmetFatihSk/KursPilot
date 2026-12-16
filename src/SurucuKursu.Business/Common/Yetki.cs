using SurucuKursu.Entities.Enums;

namespace SurucuKursu.Business.Common;

/// <summary>Uygulamadaki yetkilendirilebilir işlemler.</summary>
public enum Yetki
{
    KursiyerGoruntule,
    KursiyerYonet,
    /// <summary>Tüm derslerin listesi ve takvimi.</summary>
    DersGoruntule,
    DersPlanla,
    /// <summary>Dersi tamamlama, performans puanı ve eğitmen notu girme.</summary>
    DersDegerlendir,
    SinavGoruntule,
    SinavGir,
    OdemeGoruntule,
    OdemeAl,
    /// <summary>Eğitmen, araç ve ehliyet sınıfı listelerini görme.</summary>
    TanimGoruntule,
    /// <summary>Eğitmen, araç ve ehliyet sınıfı ekleme/düzenleme/silme.</summary>
    TanimYonet,
    /// <summary>Tüm hesaplar: personel (yönetici, sekreter, eğitmen) ve kursiyer hesapları.</summary>
    KullaniciYonet,
    /// <summary>Yalnızca kursiyer hesapları: açma, kod gönderme, aktif/pasif yapma.</summary>
    KursiyerHesabiYonet,
    RaporGoruntule,
    AiKursiyerDegerlendirme,
    AiTrafikAsistani
}

/// <summary>
/// Hangi rolün hangi yetkilere sahip olduğu (rol tabanlı yetkilendirme).
/// Kurallar tek bir tabloda toplandığı için yetki değişikliği yalnızca burada yapılır.
/// Kursiyer ve eğitmenin "kendi" kayıtlarını görmesi ayrıca servislerde kontrol edilir.
/// </summary>
public static class YetkiMatrisi
{
    private static readonly Dictionary<KullaniciRolu, HashSet<Yetki>> RolYetkileri = new()
    {
        [KullaniciRolu.Yonetici] = Enum.GetValues<Yetki>().ToHashSet(),

        [KullaniciRolu.Sekreter] = new()
        {
            Yetki.KursiyerGoruntule, Yetki.KursiyerYonet,
            Yetki.DersGoruntule, Yetki.DersPlanla,
            Yetki.SinavGoruntule, Yetki.SinavGir,
            Yetki.OdemeGoruntule, Yetki.OdemeAl,
            Yetki.TanimGoruntule,
            Yetki.RaporGoruntule,
            Yetki.KursiyerHesabiYonet,   // kaydı yapan sekreter hesabı da açar; personel hesaplarına dokunamaz
            Yetki.AiTrafikAsistani
        },

        [KullaniciRolu.Egitmen] = new()
        {
            Yetki.KursiyerGoruntule,
            Yetki.DersDegerlendir,
            Yetki.TanimGoruntule,
            Yetki.AiKursiyerDegerlendirme,
            Yetki.AiTrafikAsistani
        },

        [KullaniciRolu.Kursiyer] = new()
        {
            Yetki.AiTrafikAsistani
        }
    };

    /// <summary>Rolün yetki listesinde verilen yetkinin bulunup bulunmadığını kontrol eder.</summary>
    public static bool YetkisiVar(KullaniciRolu rol, Yetki yetki) =>
        RolYetkileri.TryGetValue(rol, out var yetkiler) && yetkiler.Contains(yetki);
}
