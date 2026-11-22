namespace SurucuKursu.Business.Common;

/// <summary>Kullanıcının rolü bir işleme izin vermediğinde fırlatılır.</summary>
public class YetkisizIslemException : IsKuraliException
{
    public YetkisizIslemException(string mesaj = "Bu işlem için yetkiniz yok.") : base(mesaj)
    {
    }
}
