namespace SurucuKursu.Business.Common;

/// <summary>
/// Bir iş kuralı ihlal edildiğinde fırlatılır
/// (ör. eğitmen o saatte dolu, teorik sınavı geçmeden direksiyon sınavı).
/// Mesajı doğrudan kullanıcıya gösterilecek şekilde yazılır.
/// </summary>
public class IsKuraliException : Exception
{
    public IsKuraliException(string mesaj) : base(mesaj)
    {
    }

    public IsKuraliException(string mesaj, Exception icHata) : base(mesaj, icHata)
    {
    }
}
