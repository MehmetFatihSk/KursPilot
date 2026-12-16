using SurucuKursu.Entities.Common;
using SurucuKursu.Entities.Enums;

namespace SurucuKursu.Entities.Entities;

/// <summary>
/// E-postayla gönderilen tek kullanımlık 6 haneli kod (hesap etkinleştirme / şifre sıfırlama).
/// Kodun kendisi değil, şifreler gibi hash'i saklanır; veritabanını gören biri kodu kullanamaz.
/// </summary>
public class DogrulamaKodu : BaseEntity
{
    public int KullaniciId { get; set; }
    public Kullanici? Kullanici { get; set; }

    public KodAmaci Amac { get; set; }

    public string KodHash { get; set; } = string.Empty;

    public DateTime SonKullanmaZamani { get; set; }

    public bool Kullanildi { get; set; }

    /// <summary>Yanlış girilme sayısı; sınır aşılınca kod geçersiz olur (tahmin etmeyi engeller).</summary>
    public int HataliDeneme { get; set; }

    /// <summary>Kod kullanılmamışsa, süresi dolmamışsa ve hatalı deneme sınırı aşılmamışsa geçerlidir.</summary>
    public bool GecerliMi(DateTime simdi, int enFazlaDeneme) =>
        !Kullanildi && simdi <= SonKullanmaZamani && HataliDeneme < enFazlaDeneme;
}
