using SurucuKursu.DataAccess.Repositories;
using SurucuKursu.Entities.Entities;

namespace SurucuKursu.Business.Eposta;

/// <summary>Kursiyere gönderilen bilgilendirme e-postalarının (ödeme, ders hatırlatma) hangi adrese gideceği.</summary>
internal static class KursiyerAdresi
{
    /// <summary>Önce kursiyerin doğrulanmış hesap e-postası, yoksa kursiyer kaydındaki e-posta; ikisi de yoksa null.</summary>
    public static string? Bul(Kursiyer kursiyer, IRepository<Kullanici> kullaniciRepo)
    {
        Kullanici? hesap = kullaniciRepo.Sorgula().FirstOrDefault(k => k.KursiyerId == kursiyer.Id);
        if (hesap is { EmailDogrulandi: true, Email: not null })
            return hesap.Email;
        return kursiyer.Email ?? hesap?.Email;
    }
}
