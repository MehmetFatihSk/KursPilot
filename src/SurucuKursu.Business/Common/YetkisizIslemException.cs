namespace SurucuKursu.Business.Common;

/// <summary>Kullanıcının rolü bir işleme izin vermediğinde fırlatılır.</summary>
public class YetkisizIslemException : IsKuraliException
{
    /// <summary>Kullanıcının rolü bu işlem için yeterli olmadığında fırlatılır.</summary>
    public YetkisizIslemException(string mesaj = "Bu işlem için yetkiniz yok.") : base(mesaj)
    {
    }
}
