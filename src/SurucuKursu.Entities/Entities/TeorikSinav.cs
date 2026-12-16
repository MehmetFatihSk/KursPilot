using SurucuKursu.Entities.Common;

namespace SurucuKursu.Entities.Entities;

/// <summary>50 soruluk e-sınav. Her soru 2 puan, geçme notu 70.</summary>
public class TeorikSinav : Sinav
{
    public const int SoruSayisi = 50;
    public const int GecmeNotu = 70;

    private int _dogruSayisi;

    public int DogruSayisi
    {
        get => _dogruSayisi;
        set => _dogruSayisi = Dogrula.Aralik(value, 0, SoruSayisi, "Doğru sayısı");
    }

    public int Puan => DogruSayisi * 100 / SoruSayisi;

    public override string SinavTuru => "Teorik Sınav";

    /// <summary>Teorik sınav, puan geçme notuna (70) ulaşırsa başarılı sayılır (çok biçimlilik).</summary>
    public override bool BasariliMi() => Puan >= GecmeNotu;
}
