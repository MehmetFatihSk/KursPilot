using SurucuKursu.Entities.Common;
using SurucuKursu.Entities.Enums;

namespace SurucuKursu.Entities.Entities;

/// <summary>Kursun direksiyon dersi ve sınavlarında kullanılan araç; her araç bir ehliyet sınıfına aittir.</summary>
public class Arac : BaseEntity
{
    private string _plaka = string.Empty;
    private string _marka = string.Empty;
    private string _model = string.Empty;
    private int _yil;

    public string Plaka
    {
        get => _plaka;
        set
        {
            // "34 abc 123" girişi "34ABC123" biçiminde saklanır
            string temiz = Dogrula.ZorunluMetin(value, "Plaka", 15).Replace(" ", "").ToUpperInvariant();
            if (temiz.Length < 5 || !char.IsDigit(temiz[0]) || !char.IsDigit(temiz[1]))
                throw new DogrulamaException("Plaka", "Plaka il kodu ile başlamalıdır (örn. 34ABC123).");
            _plaka = temiz;
        }
    }

    public string Marka
    {
        get => _marka;
        set => _marka = Dogrula.ZorunluMetin(value, "Marka", 30);
    }

    public string Model
    {
        get => _model;
        set => _model = Dogrula.ZorunluMetin(value, "Model", 30);
    }

    public int Yil
    {
        get => _yil;
        set => _yil = Dogrula.Aralik(value, 1990, DateTime.Today.Year + 1, "Model yılı");
    }

    public VitesTipi VitesTipi { get; set; } = VitesTipi.Manuel;

    public DateTime? SonBakimTarihi { get; set; }

    public bool Aktif { get; set; } = true;

    public int EhliyetSinifiId { get; set; }
    public EhliyetSinifi? EhliyetSinifi { get; set; }

    public ICollection<DireksiyonDersi> Dersler { get; set; } = new List<DireksiyonDersi>();

    /// <summary>Son bakımın üzerinden 6 aydan fazla geçmişse bakım gerekir.</summary>
    public bool BakimGerekli =>
        SonBakimTarihi is null || SonBakimTarihi.Value.AddMonths(6) < DateTime.Today;

    /// <summary>Araç listelerde "Plaka - Marka Model" biçiminde gösterilir.</summary>
    public override string ToString() => $"{Plaka} - {Marka} {Model}";
}
