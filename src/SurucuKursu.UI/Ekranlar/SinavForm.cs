using SurucuKursu.Business;
using SurucuKursu.Business.Common;
using SurucuKursu.Business.Services;
using SurucuKursu.Entities.Entities;
using SurucuKursu.Entities.Enums;
using SurucuKursu.UI.Ortak;

namespace SurucuKursu.UI.Ekranlar;

/// <summary>
/// Sınav sonucu girişi. Sınav türü seçilince ilgili alanlar görünür:
/// teorikte doğru sayısı (puan hesaplanır), direksiyonda araç, sınav görevlisinin kararı (geçti/kaldı) ve hata notları.
/// Kursiyer seçilince sınav geçmişi ve direksiyon sınavına uygunluğu (nedeniyle) kaydetmeden önce gösterilir;
/// girilen değerlerle "geçer mi" önizlemesi canlı güncellenir. Kurallar serviste ayrıca kontrol edilir.
/// </summary>
public class SinavForm : DiyalogFormu
{
    private const int TeorikDeger = 1, DireksiyonDeger = 2;

    private readonly Oturum _oturum;
    private readonly ComboBox _kursiyer;
    private readonly ComboBox _tur;
    private readonly DateTimePicker _tarih;
    private readonly NumericUpDown _dogru;
    private readonly ComboBox _arac;
    private readonly ComboBox _sonuc;
    private readonly TextBox _hataNotlari;

    private readonly Dictionary<int, Kursiyer> _kursiyerler;
    private readonly List<Arac> _araclar;

    /// <summary>Sınav sonucu girme penceresi: kursiyer, sınav türü, tarih ve sonuç alanları.</summary>
    public SinavForm(Oturum oturum) : base("Sınav sonucu gir", "Kaydet", sutunSayisi: 2, simge: Tema.Simgeler.Mezuniyet)
    {
        _oturum = oturum;

        _kursiyer = AlanEkle("Kursiyer", SecimKutusu());
        _tur = AlanEkle("Sınav türü", SecimKutusu());
        _tarih = AlanEkle("Sınav tarihi", TarihSecici());
        _dogru = AlanEkle("Doğru sayısı", SayiKutusu(0, TeorikSinav.SoruSayisi));
        _arac = AlanEkle("Sınav aracı", SecimKutusu());
        _sonuc = AlanEkle("Sonuç", SecimKutusu());
        _hataNotlari = AlanEkle("Hata notları", new TextBox { Multiline = true, MaxLength = 500, PlaceholderText = "(isteğe bağlı) Kaldıysa yapılan hatalar, ör. slalomda koni devirdi" }, yukseklik: 70, tumSatir: true);
        _sonuc.Items.Add(new Metinler.Secenek<bool>("Geçti", true));
        _sonuc.Items.Add(new Metinler.Secenek<bool>("Kaldı", false));

        _tur.Items.Add(new Metinler.Secenek<int>($"Teorik (e-sınav, {TeorikSinav.SoruSayisi} soru)", TeorikDeger));
        _tur.Items.Add(new Metinler.Secenek<int>("Direksiyon (uygulama)", DireksiyonDeger));
        _tarih.Value = DateTime.Today;

        using var servisler = new Servisler(oturum);
        _kursiyerler = servisler.Kursiyer.Listele()
            .Where(k => k.Durum is KursiyerDurumu.Aktif or KursiyerDurumu.SinavAsamasinda)
            .ToDictionary(k => k.Id);
        _kursiyer.Items.AddRange(_kursiyerler.Values.Select(k => new Metinler.Secenek<int>($"{k.AdSoyad}  —  {k.EhliyetSinifi?.Kod}", k.Id)).ToArray());
        _araclar = servisler.Arac.Listele().Where(a => a.Aktif).ToList();

        _kursiyer.SelectedIndexChanged += (_, _) => { AraclariDoldur(); Guncelle(); };
        _tur.SelectedIndexChanged += (_, _) => Guncelle();
        _dogru.ValueChanged += (_, _) => Guncelle();
        _sonuc.SelectedIndexChanged += (_, _) => Guncelle();

        _tur.SelectedIndex = 0;
        Guncelle();
    }

    public int KaydedilenId { get; private set; }

    /// <summary>Kayıttan sonra gösterilecek sonuç (kursiyerin yeni durumu, kalan hak).</summary>
    public string? SonucMesaji { get; private set; }

    private bool Teorik => _tur.SelectedItem is Metinler.Secenek<int> { Deger: TeorikDeger };

    private Kursiyer? SeciliKursiyer =>
        _kursiyer.SelectedItem is Metinler.Secenek<int> s ? _kursiyerler[s.Deger] : null;

    /// <summary>Direksiyon sınavı için kursiyerin ehliyet sınıfına uygun araçlar listelenir.</summary>
    private void AraclariDoldur()
    {
        _arac.Items.Clear();
        if (SeciliKursiyer is not { } k) return;
        _arac.Items.AddRange(_araclar.Where(a => a.EhliyetSinifiId == k.EhliyetSinifiId)
            .Select(a => new Metinler.Secenek<int>($"{a.Plaka}  —  {a.Marka} {a.Model}", a.Id)).ToArray());
        if (_arac.Items.Count > 0) _arac.SelectedIndex = 0;
    }

    /// <summary>Türe göre alanları gösterir; başlıkta kursiyerin durumu, uygunluk ve sonuç önizlemesi.</summary>
    private void Guncelle()
    {
        SuspendLayout();
        AlaniGoster(_dogru, Teorik);
        AlaniGoster(_arac, !Teorik);
        AlaniGoster(_sonuc, !Teorik);
        AlaniGoster(_hataNotlari, !Teorik);
        ResumeLayout(true);

        if (SeciliKursiyer is not { } k)
        {
            AltBaslikYaz("Kursiyer ve sınav türünü seçin.");
            return;
        }

        try
        {
            using var servisler = new Servisler(_oturum);
            KursiyerSinavOzeti ozet = servisler.Sinav.SinavOzeti(k.Id);
            string onizleme = Teorik ? TeorikOnizleme(ozet) : DireksiyonOnizleme(servisler, k, ozet);
            AltBaslikYaz(GecmisSatiri(k, ozet) + "\n" + onizleme);
        }
        catch (Exception ex)
        {
            AltBaslikYaz(ex.Message);
        }
    }

    /// <summary>Kursiyerin sınav geçmişi: her türde geçti mi, kaç hak kullanıldı.</summary>
    private static string GecmisSatiri(Kursiyer k, KursiyerSinavOzeti ozet)
    {
        string Durum(bool gecti, int deneme) => gecti ? "geçti" : $"{deneme}/{SinavServisi.MaksimumHak} hak kullanıldı";
        return $"{k.AdSoyad}   ·   Teorik: {Durum(ozet.TeorikGecti, ozet.TeorikDeneme)}" +
               $"   ·   Direksiyon: {Durum(ozet.DireksiyonGecti, ozet.DireksiyonDeneme)}";
    }

    /// <summary>Girilen doğru sayısına göre puan ve sonuç.</summary>
    private string TeorikOnizleme(KursiyerSinavOzeti ozet)
    {
        if (ozet.TeorikGecti)
            return "Bu kursiyer teorik sınavı zaten geçmiş.";

        int puan = (int)_dogru.Value * 100 / TeorikSinav.SoruSayisi;
        string sonuc = puan >= TeorikSinav.GecmeNotu ? "BAŞARILI" : "başarısız";
        return $"Girilen sonuçla: {puan} puan, {sonuc}   (geçme notu {TeorikSinav.GecmeNotu}, bu {ozet.TeorikDeneme + 1}. deneme)";
    }

    /// <summary>Direksiyon sınavına uygunluk (değilse nedeni) ve seçilen sonuç.</summary>
    private string DireksiyonOnizleme(Servisler servisler, Kursiyer k, KursiyerSinavOzeti ozet)
    {
        var (uygun, neden) = servisler.Sinav.DireksiyonSinavinaUygunMu(k.Id);
        if (!uygun)
            return $"Direksiyon sınavına giremez: {neden}";

        string secim = _sonuc.SelectedItem is Metinler.Secenek<bool> s
            ? (s.Deger ? "Geçti (kursiyer mezun olacak)" : $"Kaldı (bu {ozet.DireksiyonDeneme + 1}. deneme)")
            : "sınav görevlisinin kararını seçin";
        return $"Direksiyon sınavına girebilir.   Sonuç: {secim}";
    }

    /// <summary>Seçilen sınav türüne göre teorik veya direksiyon sınavı oluşturulur ve kaydedilir.</summary>
    protected override void Kaydet()
    {
        int kursiyerId = SeciliDeger<int>(_kursiyer, "Kursiyer");
        Kursiyer k = _kursiyerler[kursiyerId];

        // Hangi nesne oluşturulacağına tür karar verir; ikisi de Sinav'dan türer
        Sinav sinav = Teorik
            ? new TeorikSinav { DogruSayisi = (int)_dogru.Value }
            : new DireksiyonSinavi
            {
                AracId = SeciliDeger<int>(_arac, "Sınav aracı"),
                Gecti = SeciliDeger<bool>(_sonuc, "Sonuç"),
                HataNotlari = _hataNotlari.Text
            };
        sinav.KursiyerId = kursiyerId;
        sinav.Tarih = _tarih.Value.Date;

        using var servisler = new Servisler(_oturum);
        servisler.Sinav.Ekle(sinav);   // hak, uygunluk ve "zaten geçti" kuralları serviste
        KaydedilenId = sinav.Id;

        int kalanHak = SinavServisi.MaksimumHak - sinav.DenemeNo;
        SonucMesaji = sinav.BasariliMi()
            ? sinav is DireksiyonSinavi
                ? $"Tebrikler! {k.AdSoyad} direksiyon sınavını geçti ve kursiyerin durumu \"Mezun\" oldu."
                : $"Tebrikler! {k.AdSoyad} teorik sınavı geçti. Kursiyerin durumu \"Sınav Aşamasında\" oldu."
            : $"{k.AdSoyad} {sinav.SinavTuru.ToLower()}ında başarısız oldu ({sinav.DenemeNo}. deneme). " +
              (kalanHak > 0 ? $"Kalan sınav hakkı: {kalanHak}." : "Sınav hakları doldu.");
    }
}
