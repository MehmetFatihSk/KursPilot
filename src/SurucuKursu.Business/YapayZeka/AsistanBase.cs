namespace SurucuKursu.Business.YapayZeka;

/// <summary>
/// Uygulamadaki yapay zekâ özelliklerinin ortak atası.
/// Her asistan kendi sistem talimatını (rolünü ve kurallarını) tanımlar.
/// </summary>
public abstract class AsistanBase
{
    protected readonly IAiServisi Ai;

    /// <summary>Asistan, hangi yapay zekâ sağlayıcısının kullanılacağını dışarıdan alır.</summary>
    protected AsistanBase(IAiServisi ai)
    {
        Ai = ai;
    }

    /// <summary>Modelin rolünü, konu sınırlarını ve yanıt biçimini belirleyen talimat.</summary>
    protected abstract string SistemTalimati { get; }

    public string SaglayiciAdi => Ai.SaglayiciAdi;
}
