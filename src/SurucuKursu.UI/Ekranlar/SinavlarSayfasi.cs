using System.ComponentModel;
using SurucuKursu.Business;
using SurucuKursu.Business.Common;
using SurucuKursu.Entities.Entities;
using SurucuKursu.UI.Ortak;

namespace SurucuKursu.UI.Ekranlar;

/// <summary>Sınav listesindeki bir satır.</summary>
public sealed class SinavSatiri
{
    [Browsable(false)] public int Id { get; init; }
    [Browsable(false)] public bool Teorik { get; init; }
    [Browsable(false)] public bool Basarili { get; init; }

    [DisplayName("Tarih")] public DateTime Tarih { get; init; }
    [DisplayName("Kursiyer")] public string Kursiyer { get; init; } = "";
    [DisplayName("Sınav")] public string Tur { get; init; } = "";
    [DisplayName("Deneme")] public string Deneme { get; init; } = "";
    [DisplayName("Ayrıntı")] public string Ayrinti { get; init; } = "";
    [DisplayName("Sonuç")] public string Sonuc { get; init; } = "";

    /// <summary>
    /// Ayrıntı metni sınavın türüne göre değişir; başarı kararı ise her sınıfın kendi
    /// BasariliMi() metodundan gelir (çok biçimlilik: aynı çağrı, türe göre farklı kural).
    /// </summary>
    public static SinavSatiri Olustur(Sinav s) => new()
    {
        Id = s.Id,
        Teorik = s is TeorikSinav,
        Basarili = s.BasariliMi(),
        Tarih = s.Tarih,
        Kursiyer = s.Kursiyer?.AdSoyad ?? "",
        Tur = s is TeorikSinav ? "Teorik" : "Direksiyon",
        Deneme = $"{s.DenemeNo} / 4",
        Ayrinti = s switch
        {
            TeorikSinav t => $"{t.DogruSayisi} / {TeorikSinav.SoruSayisi} doğru  ·  {t.Puan} puan",
            DireksiyonSinavi d => $"{d.Arac?.Plaka}" + (string.IsNullOrWhiteSpace(d.HataNotlari) ? "" : $"  ·  {d.HataNotlari}"),
            _ => ""
        },
        Sonuc = s.SonucMetni
    };
}

/// <summary>
/// Sınav sonuçları. Yönetici/sekreter tüm sınavları görür ve sonuç girer;
/// kursiyer ("Sınavlarım") yalnızca kendi sınavlarını görür.
/// </summary>
public class SinavlarSayfasi : ListeSayfasi<SinavSatiri>
{
    private readonly bool _sadeceKendi;
    private readonly ComboBox _tur;

    /// <summary>Sınav listesi kurulur; kursiyer yalnızca kendi sınavlarını görür.</summary>
    public SinavlarSayfasi(Oturum oturum, bool sadeceKendi) : base(oturum)
    {
        _sadeceKendi = sadeceKendi;

        _tur = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        _tur.Items.AddRange(new object[] { "Tüm sınavlar", "Teorik", "Direksiyon" });
        _tur.SelectedIndex = 0;
        _tur.SelectedIndexChanged += (_, _) => Yenile();
        AracEkle(new KutuCercevesi(_tur) { Width = 160 });

        if (!sadeceKendi && oturum.YetkisiVar(Yetki.SinavGir))
            DugmeEkle("+  Sınav Sonucu Gir", Yeni, tur: DugmeTuru.Birincil);
        DugmeEkle("Ayrıntılar", () => SatirAc(Secili!), secimGerekli: true);
    }

    protected override string KayitAdi => "sınav";

    /// <summary>Sınavlar arama metnine göre süzülerek listelenir.</summary>
    protected override List<SinavSatiri> SatirlariGetir(Servisler servisler, string arama)
    {
        List<Sinav> sinavlar = _sadeceKendi ? servisler.Sinav.KendiSinavlarim() : servisler.Sinav.Listele();
        return sinavlar
            .Where(s => _tur.SelectedIndex switch { 1 => s is TeorikSinav, 2 => s is DireksiyonSinavi, _ => true })
            .Where(s => arama == "" || Metinler.Icerir(s.Kursiyer?.AdSoyad, arama))
            .Select(SinavSatiri.Olustur)
            .ToList();
    }

    /// <summary>Listenin altında sınav sayısı ve başarı oranı yazılır.</summary>
    protected override string SayacMetni(List<SinavSatiri> satirlar)
    {
        int basarili = satirlar.Count(s => s.Basarili);
        string oran = satirlar.Count == 0 ? "" : $"   ·   Başarı oranı: %{basarili * 100 / satirlar.Count}";
        return $"{satirlar.Count} sınav   ·   {basarili} başarılı   ·   {satirlar.Count - basarili} başarısız{oran}";
    }

    /// <summary>İki satırın aynı sınava ait olup olmadığını Id ile karşılaştırır.</summary>
    protected override bool AyniKayit(SinavSatiri a, SinavSatiri b) => a.Id == b.Id;

    /// <summary>Tablo sütunlarının genişlikleri ve biçimleri ayarlanır.</summary>
    protected override void SutunlariDuzenle(DataGridView tablo)
    {
        tablo.Columns[nameof(SinavSatiri.Tarih)]!.DefaultCellStyle.Format = "dd.MM.yyyy";
        tablo.Columns[nameof(SinavSatiri.Tarih)]!.FillWeight = 70;
        tablo.Columns[nameof(SinavSatiri.Deneme)]!.FillWeight = 50;
        tablo.Columns[nameof(SinavSatiri.Ayrinti)]!.FillWeight = 150;
        tablo.Columns[nameof(SinavSatiri.Kursiyer)]!.DefaultCellStyle.Font = Tema.GovdeKalin;
        tablo.Columns[nameof(SinavSatiri.Kursiyer)]!.Visible = !_sadeceKendi;
    }

    /// <summary>Tür ve sonuç sütunlarının rozet renkleri: başarılı yeşil, başarısız kırmızı.</summary>
    protected override Color? RozetRengi(string sutunAdi, SinavSatiri satir) => sutunAdi switch
    {
        nameof(SinavSatiri.Tur) => satir.Teorik ? Tema.Birincil : Tema.Mor,
        nameof(SinavSatiri.Sonuc) => satir.Basarili ? Tema.Basari : Tema.Tehlike,
        _ => null
    };

    /// <summary>Satıra çift tıklanınca sınav ayrıntıları gösterilir.</summary>
    protected override void SatirAc(SinavSatiri satir)
    {
        using var form = new SinavDetayForm(Oturum, satir.Id, _sadeceKendi);
        form.ShowDialog(this);
    }

    /// <summary>Sınav sonucu girme penceresini açar.</summary>
    private void Yeni()
    {
        using var form = new SinavForm(Oturum);
        if (form.ShowDialog(this) != DialogResult.OK)
            return;
        Yenile(s => s.Id == form.KaydedilenId);
        if (form.SonucMesaji is { } mesaj)
            Mesaj.Bilgi(mesaj);
    }
}

/// <summary>Bir sınavın ayrıntıları (yalnızca görüntüleme).</summary>
public class SinavDetayForm : DiyalogFormu
{
    /// <summary>Sınav sonucunun ayrıntılarının gösterildiği salt okunur pencere.</summary>
    public SinavDetayForm(Oturum oturum, int sinavId, bool sadeceKendi)
        : base("Sınav sonucu", "Kapat", sutunSayisi: 2, simge: Tema.Simgeler.Mezuniyet)
    {
        TamamDugmesi.Visible = false;
        IptalDugmesi.Text = "Kapat";

        using var servisler = new Servisler(oturum);
        Sinav s = (sadeceKendi ? servisler.Sinav.KendiSinavlarim() : servisler.Sinav.Listele()).First(x => x.Id == sinavId);

        AltBaslikYaz($"{s.SinavTuru}   ·   {s.Tarih:dd MMMM yyyy}   ·   {s.DenemeNo}. deneme");
        if (!sadeceKendi)
            BilgiSatiriEkle("Kursiyer", s.Kursiyer?.AdSoyad ?? "");
        switch (s)
        {
            case TeorikSinav t:
                BilgiSatiriEkle("Doğru sayısı", $"{t.DogruSayisi} / {TeorikSinav.SoruSayisi}");
                BilgiSatiriEkle("Puan", $"{t.Puan}   (geçme notu {TeorikSinav.GecmeNotu})");
                break;
            case DireksiyonSinavi d:
                BilgiSatiriEkle("Sınav aracı", $"{d.Arac?.Plaka}  –  {d.Arac?.Marka} {d.Arac?.Model}");
                BilgiSatiriEkle("Değerlendirme", "Sınav görevlisinin kararı (puan verilmez)");
                if (!string.IsNullOrWhiteSpace(d.HataNotlari))
                    AciklamaEkle("Hata notları:\n" + d.HataNotlari);
                break;
        }
        BilgiSatiriEkle("Sonuç", s.SonucMetni, s.BasariliMi() ? Tema.Basari : Tema.Tehlike);
    }

    /// <summary>Bu pencerede kaydedilecek bir şey yoktur.</summary>
    protected override void Kaydet() { }
}
