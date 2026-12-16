namespace SurucuKursu.UI.Ortak;

/// <summary>Düğme görünüm türleri.</summary>
public enum DugmeTuru { Birincil, Ikincil, Tehlike }

/// <summary>
/// Uygulamanın tüm renkleri, yazı tipleri ve kontrol biçimleri tek yerde.
/// Görünüm değişikliği yalnızca burada yapılır; DevExpress'e geçildiğinde bu sınıfın yerini
/// DevExpress'in tema (skin) sistemi alacak.
/// </summary>
public static class Tema
{
    // --- Renkler ---
    public static readonly Color Birincil = Color.FromArgb(37, 99, 235);        // mavi
    public static readonly Color BirincilKoyu = Color.FromArgb(29, 78, 216);
    public static readonly Color BirincilAcik = Color.FromArgb(219, 234, 254);
    public static readonly Color YanMenu = Color.FromArgb(15, 23, 42);           // lacivert
    public static readonly Color YanMenuUzeri = Color.FromArgb(30, 41, 59);
    public static readonly Color YanMenuYazi = Color.FromArgb(203, 213, 225);
    public static readonly Color YanMenuBaslik = Color.FromArgb(100, 116, 139);
    public static readonly Color Arkaplan = Color.FromArgb(241, 245, 249);
    public static readonly Color Kart = Color.White;
    public static readonly Color Kenar = Color.FromArgb(226, 232, 240);
    public static readonly Color Yazi = Color.FromArgb(15, 23, 42);
    public static readonly Color SolukYazi = Color.FromArgb(100, 116, 139);
    public static readonly Color Basari = Color.FromArgb(22, 163, 74);
    public static readonly Color Uyari = Color.FromArgb(217, 119, 6);
    public static readonly Color Tehlike = Color.FromArgb(220, 38, 38);
    public static readonly Color Mor = Color.FromArgb(124, 58, 237);
    public static readonly Color Gri = Color.FromArgb(100, 116, 139);

    // --- Yazı tipleri ---
    public const string YaziAilesi = "Segoe UI";
    /// <summary>Windows'un yerleşik simge yazı tipi (ek dosya gerektirmez).</summary>
    public const string SimgeAilesi = "Segoe MDL2 Assets";

    public static readonly Font Govde = new(YaziAilesi, 10F);
    public static readonly Font GovdeKalin = new(YaziAilesi, 10F, FontStyle.Bold);
    public static readonly Font Kucuk = new(YaziAilesi, 9F);
    public static readonly Font KucukKalin = new(YaziAilesi + " Semibold", 9F);
    public static readonly Font Baslik = new(YaziAilesi + " Semibold", 18F);
    public static readonly Font AltBaslik = new(YaziAilesi + " Semibold", 12F);
    public static readonly Font BuyukSayi = new(YaziAilesi + " Semibold", 22F);

    public static Font Simge(float boyut) => new(SimgeAilesi, boyut);

    /// <summary>Segoe MDL2 Assets simge kodları.</summary>
    public static class Simgeler
    {
        public const string AnaSayfa = "\uE80F";
        public const string Kisiler = "\uE716";
        public const string Kisi = "\uE77B";
        public const string Takvim = "\uE787";
        public const string Araba = "\uE804";
        public const string Belge = "\uE8A5";
        public const string Kitap = "\uE8F1";
        public const string Mezuniyet = "\uE7BE";
        public const string Sohbet = "\uE8BD";
        public const string Robot = "\uE99A";
        public const string Grafik = "\uE9D2";
        public const string Yonetici = "\uE7EF";
        public const string Anahtar = "\uE8D7";
        public const string Cikis = "\uE7E8";
        public const string Ara = "\uE721";
        public const string Saat = "\uE823";
        public const string Para = "\uE8C7";
        public const string Yildiz = "\uE734";
        public const string Onay = "\uE73E";
        public const string Kapat = "\uE8BB";
        public const string Geri = "\uE76B";
        public const string Ileri = "\uE76C";
        public const string Bilgi = "\uE946";
        public const string Uyari = "\uE7BA";
        public const string Hata = "\uE783";
        public const string Soru = "\uE897";
        public const string Yazici = "\uE749";
        public const string Buyut = "\uE8A3";
        public const string Kucult = "\uE71F";
    }

    // --- Kontrol biçimleri ---

    /// <summary>Düğmeye türüne göre (birincil, ikincil, tehlike) uygulamanın görünümü verilir.</summary>
    public static void Dugme(Button dugme, DugmeTuru tur)
    {
        (Color zemin, Color yazi, Color kenar, Color uzeri) = tur switch
        {
            DugmeTuru.Birincil => (Birincil, Color.White, Birincil, BirincilKoyu),
            DugmeTuru.Tehlike => (Kart, Tehlike, Color.FromArgb(254, 202, 202), Color.FromArgb(254, 242, 242)),
            _ => (Kart, Yazi, Kenar, Arkaplan)
        };

        dugme.FlatStyle = FlatStyle.Flat;
        dugme.BackColor = zemin;
        dugme.ForeColor = yazi;
        dugme.FlatAppearance.BorderColor = kenar;
        dugme.FlatAppearance.BorderSize = 1;
        dugme.FlatAppearance.MouseOverBackColor = uzeri;
        dugme.FlatAppearance.MouseDownBackColor = uzeri;
        dugme.Font = tur == DugmeTuru.Birincil ? KucukKalin : Kucuk;
        dugme.Cursor = Cursors.Hand;
        dugme.AutoSize = true;
        dugme.MinimumSize = new Size(96, 36);
        dugme.Padding = new Padding(10, 0, 10, 0);
        dugme.UseVisualStyleBackColor = false;
    }

    /// <summary>Uygulamanın görünümünde yeni bir düğme oluşturur.</summary>
    public static Button YeniDugme(string metin, DugmeTuru tur)
    {
        var dugme = new Button { Text = metin };
        Dugme(dugme, tur);
        return dugme;
    }

    /// <summary>Tabloya uygulamanın görünümü verilir: sade başlıklar, yatay çizgiler, açık mavi seçim.</summary>
    public static void Tablo(DataGridView tablo)
    {
        tablo.BorderStyle = BorderStyle.None;
        tablo.BackgroundColor = Kart;
        tablo.GridColor = Kenar;
        tablo.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        tablo.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        tablo.EnableHeadersVisualStyles = false;
        tablo.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        tablo.ColumnHeadersHeight = 42;
        tablo.RowTemplate.Height = 40;

        tablo.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
        tablo.ColumnHeadersDefaultCellStyle.ForeColor = SolukYazi;
        tablo.ColumnHeadersDefaultCellStyle.Font = KucukKalin;
        tablo.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(248, 250, 252);
        tablo.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 0, 0);

        tablo.DefaultCellStyle.BackColor = Kart;
        tablo.DefaultCellStyle.ForeColor = Yazi;
        tablo.DefaultCellStyle.Font = Govde;
        tablo.DefaultCellStyle.SelectionBackColor = BirincilAcik;
        tablo.DefaultCellStyle.SelectionForeColor = Yazi;
        tablo.DefaultCellStyle.Padding = new Padding(8, 0, 0, 0);
    }

    /// <summary>Bir rengin çok açık tonu (rozet zeminleri için).</summary>
    public static Color AcikTon(Color renk, float oran = 0.88f) => Color.FromArgb(
        (int)(renk.R + (255 - renk.R) * oran),
        (int)(renk.G + (255 - renk.G) * oran),
        (int)(renk.B + (255 - renk.B) * oran));

    /// <summary>Ad soyadın baş harflerini verir (ör. "Ece ŞAHİN" için "EŞ").</summary>
    public static string BasHarfler(string ad)
    {
        string[] parcalar = ad.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parcalar.Length switch
        {
            0 => "?",
            1 => parcalar[0][..1].ToUpper(),
            _ => (parcalar[0][..1] + parcalar[^1][..1]).ToUpper()
        };
    }
}
