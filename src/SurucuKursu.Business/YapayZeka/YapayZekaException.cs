namespace SurucuKursu.Business.YapayZeka;

/// <summary>Yapay zekâ işlemlerindeki hatalar. Mesajı kullanıcıya gösterilecek şekilde yazılır.</summary>
public class YapayZekaException : Exception
{
    /// <summary>Yapay zekâ hatasını, kullanıcıya gösterilecek mesajla birlikte bildirir.</summary>
    public YapayZekaException(string mesaj) : base(mesaj)
    {
    }

    /// <summary>Asıl hatayı da saklayarak yapay zekâ hatasını bildirir.</summary>
    public YapayZekaException(string mesaj, Exception icHata) : base(mesaj, icHata)
    {
    }
}
