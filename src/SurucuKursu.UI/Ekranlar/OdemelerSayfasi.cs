using System.ComponentModel;
using SurucuKursu.Business;
using SurucuKursu.Business.Common;
using SurucuKursu.Entities.Entities;
using SurucuKursu.Entities.Enums;
using SurucuKursu.UI.Ortak;

namespace SurucuKursu.UI.Ekranlar;

/// <summary>Ödeme listesindeki bir satır (Ödemeler ve Ödemelerim ekranlarında ortak).</summary>
public sealed class OdemeSatiri
{
    [Browsable(false)] public int Id { get; init; }
    [Browsable(false)] public decimal TutarDegeri { get; init; }
    [Browsable(false)] public OdemeTipi TipDegeri { get; init; }

    [DisplayName("Tarih")] public DateTime Tarih { get; init; }
    [DisplayName("Kursiyer")] public string Kursiyer { get; init; } = "";
    [DisplayName("T.C. Kimlik No")] public string TcNo { get; init; } = "";
    [DisplayName("Tutar")] public string Tutar { get; init; } = "";
    [DisplayName("Ödeme Tipi")] public string Tip { get; init; } = "";
    [DisplayName("Açıklama")] public string Aciklama { get; init; } = "";

    /// <summary>Ödeme listelerinde ortak sütun biçimi: tarih biçimi ve sağa yaslı, kalın, yeşil tutar.</summary>
    public static void SutunlariBicimle(DataGridView tablo)
    {
        tablo.Columns[nameof(Tarih)]!.DefaultCellStyle.Format = "dd.MM.yyyy";
        DataGridViewCellStyle tutar = tablo.Columns[nameof(Tutar)]!.DefaultCellStyle;
        tutar.Alignment = DataGridViewContentAlignment.MiddleRight;
        tutar.ForeColor = Tema.Basari;
        tutar.Font = Tema.GovdeKalin;
    }

    /// <summary>Ödeme tipi sütunundaki rozetin rengi; diğer sütunlar rozetsizdir.</summary>
    public static Color? RozetRengi(string sutunAdi, OdemeSatiri satir) =>
        sutunAdi != nameof(Tip) ? null : satir.TipDegeri switch
        {
            OdemeTipi.KrediKarti => Tema.Mor,
            OdemeTipi.Havale => Tema.Birincil,
            _ => Tema.Basari
        };

    public static OdemeSatiri Olustur(Odeme o) => new()
    {
        Id = o.Id,
        TutarDegeri = o.Tutar,
        TipDegeri = o.OdemeTipi,
        Tarih = o.Tarih,
        Kursiyer = o.Kursiyer?.AdSoyad ?? "",
        TcNo = o.Kursiyer?.TcNo ?? "",
        Tutar = Metinler.Para(o.Tutar),
        Tip = Metinler.OdemeTipiMetni(o.OdemeTipi),
        Aciklama = o.Aciklama ?? ""
    };
}

/// <summary>
/// Ödeme listesi (yönetici ve sekreter). Dönem filtresi ve altta toplam tahsilat.
/// "Ödeme kalan borcu aşamaz" kuralı serviste kontrol edilir.
/// </summary>
public class OdemelerSayfasi : ListeSayfasi<OdemeSatiri>
{
    private readonly ComboBox _donem;
    private readonly bool _alabilir;

    /// <summary>Ödeme listesi kurulur: dönem seçimi, ödeme alma ve silme düğmeleri.</summary>
    public OdemelerSayfasi(Oturum oturum) : base(oturum)
    {
        _alabilir = oturum.YetkisiVar(Yetki.OdemeAl);

        _donem = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        _donem.Items.AddRange(new object[] { "Tüm zamanlar", "Bu ay", "Son 3 ay", "Bu yıl" });
        _donem.SelectedIndex = 0;
        _donem.SelectedIndexChanged += (_, _) => Yenile();
        AracEkle(new KutuCercevesi(_donem) { Width = 160 });

        if (_alabilir)
        {
            DugmeEkle("+  Ödeme Al", Yeni, tur: DugmeTuru.Birincil);
            DugmeEkle("Düzenle", () => SatirAc(Secili!), secimGerekli: true);
            DugmeEkle("Sil", Sil, secimGerekli: true, tur: DugmeTuru.Tehlike);
        }
    }

    protected override string KayitAdi => "ödeme";

    /// <summary>Ödemeler seçilen döneme ve arama metnine göre süzülerek listelenir.</summary>
    protected override List<OdemeSatiri> SatirlariGetir(Servisler servisler, string arama)
    {
        DateTime bugun = DateTime.Today;
        DateTime? baslangic = _donem.SelectedIndex switch
        {
            1 => new DateTime(bugun.Year, bugun.Month, 1),
            2 => bugun.AddMonths(-3),
            3 => new DateTime(bugun.Year, 1, 1),
            _ => null
        };

        return servisler.Odeme.Listele()
            .Where(o => baslangic is null || o.Tarih >= baslangic)
            .Where(o => arama == "" || Metinler.Icerir(o.Kursiyer?.AdSoyad, arama) ||
                        (o.Kursiyer?.TcNo.Contains(arama) ?? false) || Metinler.Icerir(o.Aciklama, arama))
            .Select(OdemeSatiri.Olustur)
            .ToList();
    }

    /// <summary>Listenin altında ödeme sayısı ve toplam tutar yazılır.</summary>
    protected override string SayacMetni(List<OdemeSatiri> satirlar) =>
        $"{satirlar.Count} ödeme   ·   Toplam: {Metinler.Para(satirlar.Sum(s => s.TutarDegeri))}";

    /// <summary>İki satırın aynı ödemeye ait olup olmadığını Id ile karşılaştırır.</summary>
    protected override bool AyniKayit(OdemeSatiri a, OdemeSatiri b) => a.Id == b.Id;

    /// <summary>Tablo sütunlarının genişlikleri ve biçimleri ayarlanır.</summary>
    protected override void SutunlariDuzenle(DataGridView tablo)
    {
        OdemeSatiri.SutunlariBicimle(tablo);
        tablo.Columns[nameof(OdemeSatiri.Tarih)]!.FillWeight = 70;
        tablo.Columns[nameof(OdemeSatiri.Kursiyer)]!.DefaultCellStyle.Font = Tema.GovdeKalin;
        tablo.Columns[nameof(OdemeSatiri.Aciklama)]!.FillWeight = 150;
    }

    /// <summary>Ödeme tipi sütununun rozet rengi belirlenir.</summary>
    protected override Color? RozetRengi(string sutunAdi, OdemeSatiri satir) => OdemeSatiri.RozetRengi(sutunAdi, satir);

    /// <summary>Yetkili kullanıcı satıra çift tıklayınca ödeme düzenleme penceresi açılır.</summary>
    protected override void SatirAc(OdemeSatiri satir)
    {
        if (!_alabilir) return;
        using var form = new OdemeForm(Oturum, satir.Id);
        if (form.ShowDialog(this) == DialogResult.OK)
            Yenile();
    }

    /// <summary>Ödeme alma penceresini açar; kaydedilince e-posta bilgisi gösterilir.</summary>
    private void Yeni()
    {
        using var form = new OdemeForm(Oturum, null);
        if (form.ShowDialog(this) != DialogResult.OK)
            return;
        Yenile(s => s.Id == form.KaydedilenId);
        Mesaj.Bilgi("Ödeme kaydedildi." + (form.Bilgilendirme is null ? "" : "\n\n" + form.Bilgilendirme));
    }

    /// <summary>Onay alınırsa seçili ödeme silinir.</summary>
    private void Sil()
    {
        OdemeSatiri satir = Secili!;
        if (!Mesaj.Onay($"{satir.Kursiyer} adına {satir.Tarih:dd.MM.yyyy} tarihli {satir.Tutar} ödeme silinsin mi?\n" +
                        "Kursiyerin kalan borcu bu tutar kadar artar."))
            return;
        using (var servisler = new Servisler(Oturum))
            servisler.Odeme.Sil(satir.Id);
        Yenile();
    }
}

/// <summary>
/// Masada alınan ödemenin kaydı (POS cihazı veya nakit; uygulama kart bilgisi almaz).
/// Kursiyer seçilince kurs ücreti, ödenen ve kalan borç gösterilir;
/// "Kalanın tamamı" düğmesi tutarı kalan borca eşitler.
/// </summary>
public class OdemeForm : DiyalogFormu
{
    private readonly Oturum _oturum;
    private readonly int? _odemeId;
    private readonly ComboBox _kursiyer;
    private readonly NumericUpDown _tutar;
    private readonly DateTimePicker _tarih;
    private readonly ComboBox _tip;
    private readonly TextBox _aciklama;

    /// <summary>Kursiyer Id'sine göre kurs ücreti ve ödenen tutar (düzenlenen ödeme hariç).</summary>
    private readonly Dictionary<int, (decimal Ucret, decimal Odenen)> _borclar = new();

    /// <summary>Ödeme alma ve düzenleme penceresi: kursiyer, tutar, tarih, ödeme tipi ve açıklama.</summary>
    public OdemeForm(Oturum oturum, int? odemeId, int? kursiyerId = null)
        : base(odemeId is null ? "Ödeme al" : "Ödemeyi düzenle", "Kaydet", sutunSayisi: 2, simge: Tema.Simgeler.Para)
    {
        _oturum = oturum;
        _odemeId = odemeId;

        _kursiyer = AlanEkle("Kursiyer", SecimKutusu());
        _tutar = AlanEkle("Ödeme tutarı", SayiKutusu(0, 1_000_000, ondalik: 2));
        _tarih = AlanEkle("Tarih", TarihSecici());
        _tip = AlanEkle("Ödeme tipi", SecimKutusu());
        _aciklama = AlanEkle("Açıklama", new TextBox { MaxLength = 200, PlaceholderText = "(isteğe bağlı, ör. 2. taksit, POS fiş no)" });
        _tip.Items.AddRange(Metinler.OdemeTipiSecenekleri());

        using var servisler = new Servisler(oturum);
        Odeme? odeme = odemeId is int id ? servisler.Odeme.Getir(id) : null;

        // Ödeme alınabilecek kursiyerler: ayrılmamış olanlar (+ düzenlenen ödemenin sahibi)
        foreach (Kursiyer k in servisler.Kursiyer.Listele()
                     .Where(k => k.Durum != KursiyerDurumu.Ayrildi || k.Id == odeme?.KursiyerId))
        {
            decimal odenen = k.Odemeler.Where(o => o.Id != odemeId).Sum(o => o.Tutar);
            _borclar[k.Id] = (k.EhliyetSinifi?.Ucret ?? 0, odenen);
            decimal kalan = _borclar[k.Id].Ucret - odenen;
            _kursiyer.Items.Add(new Metinler.Secenek<int>(
                $"{k.AdSoyad}  —  {(kalan > 0 ? "kalan " + Metinler.Para(kalan) : "borcu yok")}", k.Id));
        }
        _kursiyer.SelectedIndexChanged += (_, _) => BorcBilgisiniGoster();

        if (odeme is not null)
        {
            SecimYap(_kursiyer, odeme.KursiyerId);
            _tutar.Value = odeme.Tutar;
            _tarih.Value = odeme.Tarih;
            SecimYap(_tip, odeme.OdemeTipi);
            _aciklama.Text = odeme.Aciklama ?? "";
            _kursiyer.Enabled = false;   // ödemenin kişisi değiştirilmez; yanlışsa silinip yeniden girilir
        }
        else
        {
            _tarih.Value = DateTime.Today;
            SecimYap(_tip, OdemeTipi.Nakit);
            if (kursiyerId is int secili)
                SecimYap(_kursiyer, secili);
            if (_kursiyer.SelectedItem is not null)
                _tutar.Value = Math.Max(0, Kalan());
        }

        EkDugmeEkle("Kalanın Tamamı", () => _tutar.Value = Math.Max(0, Kalan()));
        BorcBilgisiniGoster();
    }

    public int KaydedilenId { get; private set; }

    /// <summary>Yeni ödemeden sonra kursiyere giden bilgilendirme e-postasının durumu.</summary>
    public string? Bilgilendirme { get; private set; }

    /// <summary>Seçili kursiyerin kalan borcunu verir.</summary>
    private decimal Kalan() =>
        _kursiyer.SelectedItem is Metinler.Secenek<int> s && _borclar.TryGetValue(s.Deger, out var b) ? b.Ucret - b.Odenen : 0;

    /// <summary>Seçili kursiyerin kurs ücreti, ödediği ve kalan borcu pencerenin üstünde gösterilir.</summary>
    private void BorcBilgisiniGoster()
    {
        if (_kursiyer.SelectedItem is not Metinler.Secenek<int> s)
        {
            AltBaslikYaz("Ödeme alınacak kursiyeri seçin.");
            return;
        }
        var (ucret, odenen) = _borclar[s.Deger];
        AltBaslikYaz($"Kurs ücreti: {Metinler.Para(ucret)}   ·   Ödenen: {Metinler.Para(odenen)}   ·   " +
                     $"Kalan: {Metinler.Para(Math.Max(0, ucret - odenen))}");
    }

    /// <summary>Formdaki bilgiler ödemeye aktarılır ve iş katmanı üzerinden kaydedilir.</summary>
    protected override void Kaydet()
    {
        using var servisler = new Servisler(_oturum);
        Odeme o = _odemeId is int id ? servisler.Odeme.Getir(id) : new Odeme();
        o.KursiyerId = SeciliDeger<int>(_kursiyer, "Kursiyer");
        if (Kalan() <= 0)
            throw new IsKuraliException("Bu kursiyerin kurs ücretinin tamamı ödenmiş; alınacak ödeme yok.");
        o.Tutar = _tutar.Value;            // 0 ise entity "pozitif olmalı" der
        o.Tarih = _tarih.Value.Date;
        o.OdemeTipi = SeciliDeger<OdemeTipi>(_tip, "Ödeme tipi");
        o.Aciklama = _aciklama.Text;

        // Masada alınan ödeme: para POS cihazından veya nakit alınmıştır, uygulama yalnızca kaydeder
        servisler.Odeme.EkleVeyaGuncelle(o);
        KaydedilenId = o.Id;
        Bilgilendirme = servisler.Odeme.SonBilgilendirme;
    }
}
