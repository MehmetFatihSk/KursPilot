using SurucuKursu.Entities.Common;

namespace SurucuKursu.Entities.Entities;

/// <summary>Ehliyet sınıfı (B, A2, C ...). Kurs ücreti ve gerekli direksiyon saati buradan gelir.</summary>
public class EhliyetSinifi : BaseEntity
{
    private string _kod = string.Empty;
    private int _gerekliDireksiyonSaati;
    private decimal _ucret;

    public string Kod
    {
        get => _kod;
        set => _kod = Dogrula.ZorunluMetin(value, "Sınıf kodu", 5).ToUpperInvariant();
    }

    public string? Aciklama { get; set; }

    public int GerekliDireksiyonSaati
    {
        get => _gerekliDireksiyonSaati;
        set => _gerekliDireksiyonSaati = Dogrula.Aralik(value, 1, 100, "Gerekli direksiyon saati");
    }

    public decimal Ucret
    {
        get => _ucret;
        set => _ucret = Dogrula.PozitifTutar(value, "Kurs ücreti");
    }

    public ICollection<Kursiyer> Kursiyerler { get; set; } = new List<Kursiyer>();
    public ICollection<Arac> Araclar { get; set; } = new List<Arac>();

    /// <summary>Sınıf listelerde "B Sınıfı" biçiminde gösterilir.</summary>
    public override string ToString() => $"{Kod} Sınıfı";
}
