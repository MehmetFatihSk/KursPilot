namespace SurucuKursu.Entities.Enums;

public enum KursiyerDurumu
{
    Aktif = 1,
    SinavAsamasinda = 2,
    Mezun = 3,
    Ayrildi = 4
}

public enum VitesTipi
{
    Manuel = 1,
    Otomatik = 2
}

public enum DersDurumu
{
    Planlandi = 1,
    Tamamlandi = 2,
    IptalEdildi = 3,
    Gelmedi = 4
}

public enum OdemeTipi
{
    Nakit = 1,
    KrediKarti = 2,
    Havale = 3
}

public enum KullaniciRolu
{
    Yonetici = 1,
    Sekreter = 2,
    Egitmen = 3,
    Kursiyer = 4
}
