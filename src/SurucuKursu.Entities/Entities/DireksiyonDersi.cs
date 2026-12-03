using SurucuKursu.Entities.Common;
using SurucuKursu.Entities.Enums;

namespace SurucuKursu.Entities.Entities;

/// <summary>
/// Bir kursiyerin, bir eğitmenle, bir araçta aldığı direksiyon dersi.
/// Kursiyer, Egitmen ve Arac tablolarını birbirine bağlar.
/// </summary>
public class DireksiyonDersi : BaseEntity
{
    private int _sureDakika = 50;
    private int? _performans;
    private string? _egitmenNotu;

    public int KursiyerId { get; set; }
    public Kursiyer? Kursiyer { get; set; }

    public int EgitmenId { get; set; }
    public Egitmen? Egitmen { get; set; }

    public int AracId { get; set; }
    public Arac? Arac { get; set; }

    public DateTime BaslangicZamani { get; set; }

    public int SureDakika
    {
        get => _sureDakika;
        set => _sureDakika = Dogrula.Aralik(value, 30, 180, "Ders süresi (dk)");
    }

    public DersDurumu Durum { get; set; } = DersDurumu.Planlandi;

    /// <summary>Eğitmenin verdiği 1-5 arası performans puanı (ders tamamlanınca girilir).</summary>
    public int? Performans
    {
        get => _performans;
        set => _performans = value is null ? null : Dogrula.Aralik(value.Value, 1, 5, "Performans puanı");
    }

    /// <summary>Eğitmenin gözlemleri. Yapay zekâ değerlendirmesinde kullanılır.</summary>
    public string? EgitmenNotu
    {
        get => _egitmenNotu;
        set => _egitmenNotu = Dogrula.OpsiyonelMetin(value, "Eğitmen notu", 500);
    }

    /// <summary>
    /// Kursiyere ders hatırlatma e-postasının gönderildiği zaman; henüz gönderilmediyse null.
    /// Dersin saati, süresi, eğitmeni veya aracı değişirse sıfırlanır ve yeni bilgilerle tekrar hatırlatılır.
    /// </summary>
    public DateTime? HatirlatilanZaman { get; set; }

    public DateTime BitisZamani => BaslangicZamani.AddMinutes(SureDakika);

    /// <summary>İki dersin zaman aralıkları kesişiyor mu? (iptal edilen dersler sayılmaz)</summary>
    public bool ZamanCakisiyor(DireksiyonDersi diger)
    {
        if (Durum == DersDurumu.IptalEdildi || diger.Durum == DersDurumu.IptalEdildi)
            return false;

        return BaslangicZamani < diger.BitisZamani && diger.BaslangicZamani < BitisZamani;
    }
}
