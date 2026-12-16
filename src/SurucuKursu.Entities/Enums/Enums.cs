namespace SurucuKursu.Entities.Enums;

/// <summary>Kursiyerin kurstaki aşaması.</summary>
public enum KursiyerDurumu
{
    Aktif = 1,
    SinavAsamasinda = 2,
    Mezun = 3,
    Ayrildi = 4
}

/// <summary>Aracın vites türü.</summary>
public enum VitesTipi
{
    Manuel = 1,
    Otomatik = 2
}

/// <summary>Direksiyon dersinin durumu.</summary>
public enum DersDurumu
{
    Planlandi = 1,
    Tamamlandi = 2,
    IptalEdildi = 3,
    Gelmedi = 4
}

/// <summary>Ödemenin alındığı yöntem.</summary>
public enum OdemeTipi
{
    Nakit = 1,
    KrediKarti = 2,
    Havale = 3
}

/// <summary>Uygulamadaki roller; her rolün yetkileri YetkiMatrisi'nde tanımlıdır.</summary>
public enum KullaniciRolu
{
    Yonetici = 1,
    Sekreter = 2,
    Egitmen = 3,
    Kursiyer = 4
}

/// <summary>E-postayla gönderilen kodun ne için olduğu.</summary>
public enum KodAmaci
{
    /// <summary>Yeni açılan hesap: kullanıcı ilk şifresini kendisi belirler.</summary>
    HesapEtkinlestirme = 1,
    /// <summary>"Şifremi unuttum" veya yöneticinin gönderdiği sıfırlama kodu.</summary>
    SifreSifirlama = 2
}
