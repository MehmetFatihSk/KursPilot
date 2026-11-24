using SurucuKursu.Entities.Common;

namespace SurucuKursu.Entities.Entities;

/// <summary>
/// Uygulamalı direksiyon sınavı. Puan verilmez: sınav görevlisi kursiyerin geçip geçmediğine
/// karar verir. Kaldıysa nedeni (yapılan hatalar) isteğe bağlı olarak not edilir.
/// </summary>
public class DireksiyonSinavi : Sinav
{
    private string? _hataNotlari;

    public int AracId { get; set; }
    public Arac? Arac { get; set; }

    /// <summary>Sınav görevlisinin kararı.</summary>
    public bool Gecti { get; set; }

    public string? HataNotlari
    {
        get => _hataNotlari;
        set => _hataNotlari = Dogrula.OpsiyonelMetin(value, "Hata notları", 500);
    }

    public override string SinavTuru => "Direksiyon Sınavı";

    /// <summary>Teorik sınavda başarı puana göre hesaplanır; direksiyonda görevlinin kararıdır (çok biçimlilik).</summary>
    public override bool BasariliMi() => Gecti;
}
