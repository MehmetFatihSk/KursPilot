using SurucuKursu.Entities.Common;
using SurucuKursu.Entities.Enums;

namespace SurucuKursu.Entities.Entities;

/// <summary>Kursiyerin kurs ücreti için yaptığı bir ödeme.</summary>
public class Odeme : BaseEntity
{
    private decimal _tutar;
    private string? _aciklama;

    public int KursiyerId { get; set; }
    public Kursiyer? Kursiyer { get; set; }

    public decimal Tutar
    {
        get => _tutar;
        set => _tutar = Dogrula.PozitifTutar(value, "Ödeme tutarı");
    }

    public DateTime Tarih { get; set; } = DateTime.Today;

    public OdemeTipi OdemeTipi { get; set; } = OdemeTipi.Nakit;

    public string? Aciklama
    {
        get => _aciklama;
        set => _aciklama = Dogrula.OpsiyonelMetin(value, "Açıklama", 200);
    }
}
