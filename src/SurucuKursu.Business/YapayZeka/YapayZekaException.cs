namespace SurucuKursu.Business.YapayZeka;

/// <summary>Yapay zekâ işlemlerindeki hatalar. Mesajı kullanıcıya gösterilecek şekilde yazılır.</summary>
public class YapayZekaException : Exception
{
    public YapayZekaException(string mesaj) : base(mesaj)
    {
    }

    public YapayZekaException(string mesaj, Exception icHata) : base(mesaj, icHata)
    {
    }
}
