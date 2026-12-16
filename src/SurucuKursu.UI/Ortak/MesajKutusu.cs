namespace SurucuKursu.UI.Ortak;

/// <summary>Mesaj kutusunun türü: başlığı, simgesi, rengi ve düğmeleri buna göre belirlenir.</summary>
public enum MesajTuru { Bilgi, Uyari, Hata, Onay }

/// <summary>
/// Uygulamanın kendi mesaj kutusu (Windows'un standart MessageBox'ı yerine). Diğer pencerelerle aynı
/// görünümdedir: üstte lacivert başlık bandı ve türe göre renkli simge, ortada mesaj, altta düğmeler.
/// Mesajın ilk satırı kalın yazılır (özet), kalan satırlar normal yazıyla ayrıntıyı verir.
/// Doğrudan kullanılmaz; Mesaj sınıfının metotları üzerinden açılır.
/// </summary>
public class MesajKutusu : DiyalogFormu
{
    /// <summary>Bu uzunluğu aşan mesajlar iki sütun genişliğindeki pencerede gösterilir.</summary>
    private const int GenisPencereSiniri = 150;

    /// <summary>Mesajın ilk satırı kalın özet, kalanı ayrıntı olarak yazılır; düğmeler türe göre belirlenir.</summary>
    public MesajKutusu(string metin, MesajTuru tur)
        : base(Baslik(tur), tur == MesajTuru.Onay ? "Evet" : "Tamam",
               sutunSayisi: metin.Length > GenisPencereSiniri ? 2 : 1,
               simge: Simge(tur), simgeRengi: Renk(tur))
    {
        Metin = metin;
        Text = "KursPilot";

        string[] parcalar = metin.Trim().Split('\n', 2);
        MetinEkle(parcalar[0].Trim(), Tema.GovdeKalin);
        if (parcalar.Length > 1 && parcalar[1].Trim().Length > 0)
            MetinEkle(parcalar[1].Trim(), Tema.Govde);

        if (tur == MesajTuru.Onay)
        {
            IptalDugmesi.Text = "Hayır";
        }
        else
        {
            // Tek düğme: Esc ve sağ üstteki kapatma da "Tamam" gibi çalışır
            IptalDugmesi.Visible = false;
            CancelButton = TamamDugmesi;
        }
    }

    /// <summary>Gösterilen mesaj (denemelerde mesajı okumak için de kullanılır).</summary>
    public string Metin { get; }

    /// <summary>Mesaj kutusunda kaydedilecek bir şey yoktur; düğme yalnızca pencereyi kapatır.</summary>
    protected override void Kaydet()
    {
    }

    /// <summary>Mesaj metni verilen yazı tipiyle pencereye eklenir.</summary>
    private void MetinEkle(string metin, Font yazi)
    {
        Label etiket = AciklamaEkle(metin);
        etiket.Font = yazi;
        etiket.ForeColor = Tema.Yazi;
        etiket.BackColor = Tema.Kart;
        etiket.Padding = new Padding(0);
        etiket.Margin = new Padding(0, 0, 0, 10);
    }

    /// <summary>Mesaj türüne göre pencere başlığı.</summary>
    private static string Baslik(MesajTuru tur) => tur switch
    {
        MesajTuru.Uyari => "Uyarı",
        MesajTuru.Hata => "Beklenmeyen hata",
        MesajTuru.Onay => "Onay",
        _ => "Bilgi"
    };

    /// <summary>Mesaj türüne göre simge.</summary>
    private static string Simge(MesajTuru tur) => tur switch
    {
        MesajTuru.Uyari => Tema.Simgeler.Uyari,
        MesajTuru.Hata => Tema.Simgeler.Hata,
        MesajTuru.Onay => Tema.Simgeler.Soru,
        _ => Tema.Simgeler.Bilgi
    };

    /// <summary>Mesaj türüne göre simgenin rengi.</summary>
    private static Color Renk(MesajTuru tur) => tur switch
    {
        MesajTuru.Uyari => Tema.Uyari,
        MesajTuru.Hata => Tema.Tehlike,
        _ => Tema.Birincil
    };
}
