namespace SurucuKursu.Business.Common;

/// <summary>
/// Bir iş kuralı ihlal edildiğinde fırlatılır
/// (ör. eğitmen o saatte dolu, teorik sınavı geçmeden direksiyon sınavı).
/// Mesajı doğrudan kullanıcıya gösterilecek şekilde yazılır.
/// </summary>
public class IsKuraliException : Exception
{
    /// <summary>Kural ihlalini, kullanıcıya gösterilecek mesajla birlikte bildirir.</summary>
    public IsKuraliException(string mesaj) : base(mesaj)
    {
    }

    /// <summary>Asıl hatayı (iç hata) da saklayarak kural ihlalini bildirir.</summary>
    public IsKuraliException(string mesaj, Exception icHata) : base(mesaj, icHata)
    {
    }
}
