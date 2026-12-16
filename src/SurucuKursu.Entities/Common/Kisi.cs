using System.Globalization;

namespace SurucuKursu.Entities.Common;

/// <summary>
/// Kursiyer ve Egitmen'in ortak özelliklerini taşıyan soyut sınıf.
/// Veritabanında ayrı bir tablosu yoktur; alanları türeyen sınıfların tablolarına eklenir.
/// Property'ler set edilirken doğrulanır (kapsülleme).
/// </summary>
public abstract class Kisi : BaseEntity
{
    private static readonly CultureInfo Turkce = new("tr-TR");

    private string _tcNo = string.Empty;
    private string _ad = string.Empty;
    private string _soyad = string.Empty;
    private string _telefon = string.Empty;
    private string? _email;

    public string TcNo
    {
        get => _tcNo;
        set => _tcNo = Dogrula.TcKimlikNo(value);
    }

    public string Ad
    {
        get => _ad;
        set => _ad = Dogrula.ZorunluMetin(value, "Ad", 50);
    }

    public string Soyad
    {
        get => _soyad;
        set => _soyad = Dogrula.ZorunluMetin(value, "Soyad", 50).ToUpper(Turkce);
    }

    public string Telefon
    {
        get => _telefon;
        set => _telefon = Dogrula.Telefon(value);
    }

    public string? Email
    {
        get => _email;
        set => _email = Dogrula.Email(value);
    }

    /// <summary>Hesaplanan alan; veritabanına yazılmaz.</summary>
    public string AdSoyad => $"{Ad} {Soyad}";

    /// <summary>Her alt sınıf kendi rolünü söyler (çok biçimlilik).</summary>
    public abstract string RolAdi { get; }

    /// <summary>Kişi listelerde "Ad Soyad (Rol)" biçiminde gösterilir.</summary>
    public override string ToString() => $"{AdSoyad} ({RolAdi})";
}
