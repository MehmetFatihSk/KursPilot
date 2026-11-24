using SurucuKursu.Entities.Enums;

namespace SurucuKursu.UI.Ortak;

/// <summary>Enum değerlerinin ve sayıların ekranda görünen Türkçe karşılıkları.</summary>
public static class Metinler
{
    public static string Durum(KursiyerDurumu durum) => durum switch
    {
        KursiyerDurumu.Aktif => "Aktif",
        KursiyerDurumu.SinavAsamasinda => "Sınav Aşamasında",
        KursiyerDurumu.Mezun => "Mezun",
        KursiyerDurumu.Ayrildi => "Ayrıldı",
        _ => durum.ToString()
    };

    public static string Vites(VitesTipi vites) => vites == VitesTipi.Otomatik ? "Otomatik" : "Manuel";

    public static string AktifMi(bool aktif) => aktif ? "Aktif" : "Pasif";

    private static readonly System.Globalization.CompareInfo Turkce = new System.Globalization.CultureInfo("tr-TR").CompareInfo;

    /// <summary>Türkçe harflere uygun, büyük/küçük harf duyarsız "içeriyor mu" (liste aramaları için).</summary>
    public static bool Icerir(string? kaynak, string aranan) =>
        kaynak is not null && Turkce.IndexOf(kaynak, aranan, System.Globalization.CompareOptions.IgnoreCase) >= 0;

    /// <summary>05321112233 → 0532 111 22 33</summary>
    public static string Telefon(string telefon) =>
        telefon.Length == 11 ? $"{telefon[..4]} {telefon[4..7]} {telefon[7..9]} {telefon[9..]}" : telefon;

    public static string Para(decimal tutar) => tutar.ToString("N2") + " ₺";

    /// <summary>ComboBox'ta görünen metin ile asıl değeri birlikte tutar.</summary>
    public sealed record Secenek<T>(string Metin, T Deger)
    {
        public override string ToString() => Metin;
    }

    public static Secenek<VitesTipi>[] VitesSecenekleri() =>
        Enum.GetValues<VitesTipi>().Select(v => new Secenek<VitesTipi>(Vites(v), v)).ToArray();

    public static Secenek<KursiyerDurumu>[] DurumSecenekleri() =>
        Enum.GetValues<KursiyerDurumu>().Select(d => new Secenek<KursiyerDurumu>(Durum(d), d)).ToArray();
}
