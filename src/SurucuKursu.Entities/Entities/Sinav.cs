using SurucuKursu.Entities.Common;

namespace SurucuKursu.Entities.Entities;

/// <summary>
/// Sınavların soyut atası. TeorikSinav ve DireksiyonSinavi bundan türer.
/// Veritabanında tek tabloda tutulur (TPH); türü bir "discriminator" sütunu belirler.
/// </summary>
public abstract class Sinav : BaseEntity
{
    private int _denemeNo = 1;

    public int KursiyerId { get; set; }
    public Kursiyer? Kursiyer { get; set; }

    public DateTime Tarih { get; set; }

    /// <summary>Kursiyerin bu türdeki kaçıncı denemesi (MEB kuralı: en fazla 4 hak).</summary>
    public int DenemeNo
    {
        get => _denemeNo;
        set => _denemeNo = Dogrula.Aralik(value, 1, 4, "Deneme numarası");
    }

    /// <summary>Sınavın türünü belirten ad (her alt sınıf kendisi verir).</summary>
    public abstract string SinavTuru { get; }

    /// <summary>
    /// Sınavı geçip geçmediği. Her sınav türünün kendi kuralı vardır (çok biçimlilik).
    /// </summary>
    public abstract bool BasariliMi();

    public string SonucMetni => BasariliMi() ? "Başarılı" : "Başarısız";

    /// <summary>Sınav listelerde "Tür - Tarih - Sonuç" biçiminde gösterilir.</summary>
    public override string ToString() => $"{SinavTuru} - {Tarih:dd.MM.yyyy} - {SonucMetni}";
}
