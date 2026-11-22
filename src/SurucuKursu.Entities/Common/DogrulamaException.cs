namespace SurucuKursu.Entities.Common;

/// <summary>
/// Geçersiz bir veri girildiğinde fırlatılan özel istisna.
/// Arayüz bu istisnayı yakalayıp kullanıcıya anlamlı bir mesaj gösterir.
/// </summary>
public class DogrulamaException : Exception
{
    public string AlanAdi { get; }

    public DogrulamaException(string alanAdi, string mesaj) : base(mesaj)
    {
        AlanAdi = alanAdi;
    }
}
