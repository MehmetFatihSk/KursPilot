using SurucuKursu.Entities.Enums;

namespace SurucuKursu.UI.Ortak;

/// <summary>Enum değerlerinin ve sayıların ekranda görünen Türkçe karşılıkları.</summary>
public static class Metinler
{
    /// <summary>Ders durumunun ekranda görünen adı.</summary>
    public static string DersDurumuMetni(DersDurumu durum) => durum switch
    {
        DersDurumu.Tamamlandi => "Tamamlandı",
        DersDurumu.IptalEdildi => "İptal edildi",
        DersDurumu.Gelmedi => "Gelmedi",
        _ => "Planlandı"
    };

    /// <summary>Takvimde ve listelerde ders durumunun rengi.</summary>
    public static Color DersRengi(DersDurumu durum) => durum switch
    {
        DersDurumu.Tamamlandi => Tema.Basari,
        DersDurumu.IptalEdildi => Tema.Gri,
        DersDurumu.Gelmedi => Tema.Tehlike,
        _ => Tema.Birincil
    };

    /// <summary>Kursiyer durumunun ekranda görünen adı.</summary>
    public static string Durum(KursiyerDurumu durum) => durum switch
    {
        KursiyerDurumu.Aktif => "Aktif",
        KursiyerDurumu.SinavAsamasinda => "Sınav Aşamasında",
        KursiyerDurumu.Mezun => "Mezun",
        KursiyerDurumu.Ayrildi => "Ayrıldı",
        _ => durum.ToString()
    };

    /// <summary>Vites tipinin ekranda görünen adı.</summary>
    public static string Vites(VitesTipi vites) => vites == VitesTipi.Otomatik ? "Otomatik" : "Manuel";

    /// <summary>Aktiflik bilgisini "Aktif" veya "Pasif" olarak yazar.</summary>
    public static string AktifMi(bool aktif) => aktif ? "Aktif" : "Pasif";

    private static readonly System.Globalization.CompareInfo Turkce = new System.Globalization.CultureInfo("tr-TR").CompareInfo;

    /// <summary>Türkçe harflere uygun, büyük/küçük harf duyarsız "içeriyor mu" (liste aramaları için).</summary>
    public static bool Icerir(string? kaynak, string aranan) =>
        kaynak is not null && Turkce.IndexOf(kaynak, aranan, System.Globalization.CompareOptions.IgnoreCase) >= 0;

    /// <summary>Telefonu gruplar halinde yazar: 05321112233 için "0532 111 22 33".</summary>
    public static string Telefon(string telefon) =>
        telefon.Length == 11 ? $"{telefon[..4]} {telefon[4..7]} {telefon[7..9]} {telefon[9..]}" : telefon;

    /// <summary>Tutarı kuruşlu ve TL simgesiyle yazar (ör. 1.250,00 ₺).</summary>
    public static string Para(decimal tutar) => tutar.ToString("N2") + " ₺";

    /// <summary>Kuruşsuz tutar (özet kutucuklarında yer kazanmak için): 37.000 ₺.</summary>
    public static string TamPara(decimal tutar) => tutar.ToString("N0") + " ₺";

    /// <summary>ComboBox'ta görünen metin ile asıl değeri birlikte tutar.</summary>
    public sealed record Secenek<T>(string Metin, T Deger)
    {
        /// <summary>Açılır listede seçeneğin metni görünür.</summary>
        public override string ToString() => Metin;
    }

    /// <summary>Ödeme tipinin ekranda görünen adı.</summary>
    public static string OdemeTipiMetni(OdemeTipi tip) => tip switch
    {
        Entities.Enums.OdemeTipi.KrediKarti => "Kredi Kartı (POS)",
        Entities.Enums.OdemeTipi.Havale => "Havale / EFT",
        _ => "Nakit"
    };

    /// <summary>Açılır liste için bütün ödeme tipleri.</summary>
    public static Secenek<OdemeTipi>[] OdemeTipiSecenekleri() =>
        Enum.GetValues<OdemeTipi>().Select(t => new Secenek<OdemeTipi>(OdemeTipiMetni(t), t)).ToArray();

    /// <summary>Açılır liste için bütün vites tipleri.</summary>
    public static Secenek<VitesTipi>[] VitesSecenekleri() =>
        Enum.GetValues<VitesTipi>().Select(v => new Secenek<VitesTipi>(Vites(v), v)).ToArray();

    /// <summary>Açılır liste için bütün kursiyer durumları.</summary>
    public static Secenek<KursiyerDurumu>[] DurumSecenekleri() =>
        Enum.GetValues<KursiyerDurumu>().Select(d => new Secenek<KursiyerDurumu>(Durum(d), d)).ToArray();

    // ---------- Yapay zekâ yanıtları ----------

    /// <summary>
    /// Yapay zekâ yanıtını satırlara böler ve Markdown işaretlerini sadeleştirir:
    /// "* madde" tireli maddeye, "# başlık" kalın yazıya ("**başlık**") çevrilir. Kalın yazı işaretleri korunur.
    /// </summary>
    public static IEnumerable<string> YanitSatirlari(string yanit) =>
        yanit.Replace("\r", "").Split('\n').Select(YanitSatiri);

    /// <summary>Yanıtı işaretsiz düz metne çevirir (sohbet balonları için).</summary>
    public static string DuzMetin(string yanit) =>
        string.Join("\r\n", YanitSatirlari(yanit).Select(s => s.Replace("**", ""))).Trim();

    /// <summary>Yanıtın bir satırındaki yıldızlı madde tireye, başlık işareti kalın yazıya çevrilir.</summary>
    private static string YanitSatiri(string satir)
    {
        string s = satir.TrimEnd();
        string girinti = s[..(s.Length - s.TrimStart().Length)];
        string icerik = s.TrimStart();

        if (icerik.StartsWith("* "))
            return girinti + "- " + icerik[2..];
        if (icerik.StartsWith('#'))
            return "**" + icerik.TrimStart('#').Trim().Replace("**", "") + "**";
        return s;
    }
}
