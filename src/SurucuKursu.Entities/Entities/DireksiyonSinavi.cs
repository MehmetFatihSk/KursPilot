using SurucuKursu.Entities.Common;

namespace SurucuKursu.Entities.Entities;

/// <summary>
/// Uygulamalı direksiyon sınavı. Kritik bir hata (ör. kırmızı ışıkta geçme)
/// puandan bağımsız olarak sınavı kaybettirir.
/// </summary>
public class DireksiyonSinavi : Sinav
{
    public const int GecmeNotu = 70;

    private int _puan;
    private string? _hataNotlari;

    public int AracId { get; set; }
    public Arac? Arac { get; set; }

    public int Puan
    {
        get => _puan;
        set => _puan = Dogrula.Aralik(value, 0, 100, "Sınav puanı");
    }

    public bool KritikHataVar { get; set; }

    public string? HataNotlari
    {
        get => _hataNotlari;
        set => _hataNotlari = Dogrula.OpsiyonelMetin(value, "Hata notları", 500);
    }

    public override string SinavTuru => "Direksiyon Sınavı";

    public override bool BasariliMi() => !KritikHataVar && Puan >= GecmeNotu;
}
