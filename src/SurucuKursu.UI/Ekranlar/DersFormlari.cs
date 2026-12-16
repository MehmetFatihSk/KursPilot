using SurucuKursu.Business;
using SurucuKursu.Business.Common;
using SurucuKursu.Entities.Entities;
using SurucuKursu.Entities.Enums;
using SurucuKursu.UI.Ortak;

namespace SurucuKursu.UI.Ekranlar;

/// <summary>
/// Direksiyon dersi planlama / düzenleme. Kursiyer seçilince yalnızca onun ehliyet sınıfına uygun,
/// kullanımdaki araçlar listelenir. Eğitmen, araç veya kursiyer seçilen saatte başka bir dersteyse
/// form kaydetmeden önce kırmızı bir uyarıyla gösterir; kayıt sırasında servis aynı kontrolü yapıp kaydı reddeder.
/// </summary>
public class DersForm : DiyalogFormu
{
    private readonly Oturum _oturum;
    private readonly int? _dersId;
    private readonly ComboBox _kursiyer;
    private readonly ComboBox _egitmen;
    private readonly ComboBox _arac;
    private readonly DateTimePicker _tarih;
    private readonly DateTimePicker _saat;
    private readonly NumericUpDown _sure;
    private readonly Label _cakismaUyarisi;

    private readonly Dictionary<int, Kursiyer> _kursiyerler;
    private readonly List<Arac> _araclar;
    private readonly int? _mevcutAracId;

    /// <summary>Ders planlama ve düzenleme penceresi: kursiyer, eğitmen, araç, süre, tarih ve saat.</summary>
    public DersForm(Oturum oturum, int? dersId, DateTime? baslangic = null)
        : base(dersId is null ? "Ders planla" : "Dersi düzenle", "Kaydet", sutunSayisi: 2, simge: Tema.Simgeler.Takvim)
    {
        _oturum = oturum;
        _dersId = dersId;

        _kursiyer = AlanEkle("Kursiyer", SecimKutusu());
        _egitmen = AlanEkle("Eğitmen", SecimKutusu());
        _arac = AlanEkle("Araç", SecimKutusu());
        _sure = AlanEkle("Ders süresi (dk)", SayiKutusu(30, 180));
        _tarih = AlanEkle("Tarih", TarihSecici());
        _saat = AlanEkle("Başlangıç saati", new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "HH:mm", ShowUpDown = true });

        _cakismaUyarisi = AciklamaEkle("");
        _cakismaUyarisi.ForeColor = Tema.Tehlike;
        _cakismaUyarisi.BackColor = Tema.AcikTon(Tema.Tehlike, 0.92f);
        AlaniGoster(_cakismaUyarisi, false);

        using var servisler = new Servisler(oturum);
        DireksiyonDersi? ders = dersId is int id ? servisler.Ders.Getir(id) : null;
        _mevcutAracId = ders?.AracId;

        // Ders planlanabilecek kursiyerler: aktif / sınav aşamasında (+ düzenlenen dersin kursiyeri)
        _kursiyerler = servisler.Kursiyer.Listele()
            .Where(k => k.Durum is KursiyerDurumu.Aktif or KursiyerDurumu.SinavAsamasinda || k.Id == ders?.KursiyerId)
            .ToDictionary(k => k.Id);
        _kursiyer.Items.AddRange(_kursiyerler.Values.Select(k => new Metinler.Secenek<int>(
            $"{k.AdSoyad}  —  {k.EhliyetSinifi?.Kod}, {k.TamamlananDireksiyonSaati:0.#}/{k.EhliyetSinifi?.GerekliDireksiyonSaati} saat", k.Id)).ToArray());

        _egitmen.Items.AddRange(servisler.Egitmen.Listele()
            .Where(e => e.Aktif || e.Id == ders?.EgitmenId)
            .Select(e => new Metinler.Secenek<int>(e.AdSoyad, e.Id)).ToArray());

        _araclar = servisler.Arac.Listele();
        _kursiyer.SelectedIndexChanged += (_, _) => KursiyerDegisti();

        if (ders is not null)
        {
            SecimYap(_kursiyer, ders.KursiyerId);
            SecimYap(_egitmen, ders.EgitmenId);
            SecimYap(_arac, ders.AracId);
            _tarih.Value = ders.BaslangicZamani.Date;
            _saat.Value = ders.BaslangicZamani;
            _sure.Value = ders.SureDakika;
        }
        else
        {
            DateTime zaman = baslangic ?? DateTime.Today.AddDays(1).AddHours(10);
            _tarih.Value = zaman.Date;
            _saat.Value = zaman;
            _sure.Value = 50;
            if (_egitmen.Items.Count > 0) _egitmen.SelectedIndex = 0;
            AltBaslikYaz("Kursiyer seçin; araç listesi kursiyerin ehliyet sınıfına göre süzülür.");
        }

        // Başlangıç değerleri yerleştikten sonra her değişiklikte çakışma yeniden kontrol edilir
        _kursiyer.SelectedIndexChanged += (_, _) => CakismayiGoster();
        _egitmen.SelectedIndexChanged += (_, _) => CakismayiGoster();
        _arac.SelectedIndexChanged += (_, _) => CakismayiGoster();
        _tarih.ValueChanged += (_, _) => CakismayiGoster();
        _saat.ValueChanged += (_, _) => CakismayiGoster();
        _sure.ValueChanged += (_, _) => CakismayiGoster();
        CakismayiGoster();
    }

    public int KaydedilenId { get; private set; }

    /// <summary>
    /// Seçilen eğitmen, araç veya kursiyerin bu saatte başka bir dersi varsa formun altında kırmızı uyarı gösterir.
    /// Seçimler henüz tamamlanmadıysa uyarı gizlenir.
    /// </summary>
    private void CakismayiGoster()
    {
        if (_kursiyer.SelectedItem is not Metinler.Secenek<int> kursiyer
            || _egitmen.SelectedItem is not Metinler.Secenek<int> egitmen
            || _arac.SelectedItem is not Metinler.Secenek<int> arac)
        {
            AlaniGoster(_cakismaUyarisi, false);
            return;
        }

        var ders = new DireksiyonDersi
        {
            Id = _dersId ?? 0,   // düzenlenen ders kendisiyle çakışmış sayılmasın
            KursiyerId = kursiyer.Deger,
            EgitmenId = egitmen.Deger,
            AracId = arac.Deger,
            SureDakika = (int)_sure.Value,
            BaslangicZamani = SecilenZaman()
        };

        using var servisler = new Servisler(_oturum);
        List<string> cakismalar = servisler.Ders.CakismalariBul(ders);
        _cakismaUyarisi.Text = "Bu saatte çakışma var, bu hâliyle kaydedilemez:\n" + string.Join("\n", cakismalar);
        AlaniGoster(_cakismaUyarisi, cakismalar.Count > 0);
    }

    /// <summary>Tarih ve saat kutularından dersin başlangıç zamanını oluşturur.</summary>
    private DateTime SecilenZaman() =>
        _tarih.Value.Date.AddHours(_saat.Value.Hour).AddMinutes(_saat.Value.Minute);

    /// <summary>Kursiyerin sınıfına uygun ve kullanımdaki araçları listeler, ilerlemesini gösterir.</summary>
    private void KursiyerDegisti()
    {
        if (_kursiyer.SelectedItem is not Metinler.Secenek<int> s) return;
        Kursiyer k = _kursiyerler[s.Deger];

        object? onceki = _arac.SelectedItem;
        _arac.Items.Clear();
        _arac.Items.AddRange(_araclar
            .Where(a => a.EhliyetSinifiId == k.EhliyetSinifiId && (a.Aktif || a.Id == _mevcutAracId))
            .Select(a => new Metinler.Secenek<int>($"{a.Plaka}  —  {a.Marka} {a.Model} ({Metinler.Vites(a.VitesTipi)})", a.Id)).ToArray());
        if (onceki is Metinler.Secenek<int> eski) SecimYap(_arac, eski.Deger);
        if (_arac.SelectedItem is null && _arac.Items.Count > 0) _arac.SelectedIndex = 0;

        int gereken = k.EhliyetSinifi?.GerekliDireksiyonSaati ?? 0;
        int planli = k.Dersler.Count(d => d.Durum == DersDurumu.Planlandi);
        AltBaslikYaz($"{k.AdSoyad}   ·   {k.EhliyetSinifi?.Kod} sınıfı   ·   Tamamlanan: {k.TamamlananDireksiyonSaati:0.#} / {gereken} saat" +
                     $"   ·   Planlı ders: {planli}" +
                     (_arac.Items.Count == 0 ? "\nBu sınıfa uygun, kullanımda araç yok." : ""));
    }

    /// <summary>Formdaki bilgiler derse aktarılır ve iş katmanı üzerinden kaydedilir.</summary>
    protected override void Kaydet()
    {
        using var servisler = new Servisler(_oturum);
        DireksiyonDersi d = _dersId is int id ? servisler.Ders.Getir(id) : new DireksiyonDersi();
        d.KursiyerId = SeciliDeger<int>(_kursiyer, "Kursiyer");
        d.EgitmenId = SeciliDeger<int>(_egitmen, "Eğitmen");
        d.AracId = SeciliDeger<int>(_arac, "Araç");
        d.SureDakika = (int)_sure.Value;
        d.BaslangicZamani = SecilenZaman();

        if (_dersId is null && d.BaslangicZamani < DateTime.Now)
            throw new IsKuraliException("Geçmiş bir saate yeni ders planlanamaz.");

        servisler.Ders.EkleVeyaGuncelle(d);
        KaydedilenId = d.Id;
    }
}

/// <summary>
/// Derse tıklanınca açılan bilgi penceresi. Düğmeler role ve dersin durumuna göre çıkar:
/// planlamacı için Düzenle ve İptal Et; eğitmen (kendi dersi) ve yönetici için Tamamla ve Değerlendir;
/// ders başladıysa Gelmedi.
/// </summary>
public class DersDetayForm : DiyalogFormu
{
    private readonly Oturum _oturum;
    private readonly int _dersId;

    /// <summary>Ders bilgileri gösterilir; düğmeler kullanıcının rolüne ve dersin durumuna göre eklenir.</summary>
    public DersDetayForm(Oturum oturum, int dersId) : base("Direksiyon dersi", "Kapat", sutunSayisi: 2, simge: Tema.Simgeler.Araba)
    {
        _oturum = oturum;
        _dersId = dersId;
        TamamDugmesi.Visible = false;
        IptalDugmesi.Text = "Kapat";

        using var servisler = new Servisler(oturum);
        DireksiyonDersi d = DersiGetir(servisler, dersId);

        // Başlıkta tarih ve saat, gövdede bilgi satırları
        AltBaslikYaz($"{d.BaslangicZamani:dd MMMM yyyy, dddd}   ·   {d.BaslangicZamani:HH:mm} – {d.BitisZamani:HH:mm}  ({d.SureDakika} dk)");
        BilgiSatiriEkle("Kursiyer", d.Kursiyer?.AdSoyad ?? "");
        BilgiSatiriEkle("Eğitmen", d.Egitmen?.AdSoyad ?? "");
        BilgiSatiriEkle("Araç", $"{d.Arac?.Plaka}  –  {d.Arac?.Marka} {d.Arac?.Model}");
        BilgiSatiriEkle("Durum", Metinler.DersDurumuMetni(d.Durum), Metinler.DersRengi(d.Durum));
        if (d.Performans is int p)
            BilgiSatiriEkle("Performans", $"{p} / 5  ({YildizPuani.Aciklama(p)})", Tema.Uyari);
        if (!string.IsNullOrWhiteSpace(d.EgitmenNotu))
            AciklamaEkle("Eğitmen notu:\n" + d.EgitmenNotu);

        if (d.Durum != DersDurumu.Planlandi)
            return;

        bool planlayabilir = oturum.YetkisiVar(Yetki.DersPlanla);
        bool kendiDersi = oturum.Rol == KullaniciRolu.Egitmen && oturum.EgitmenId == d.EgitmenId;
        bool degerlendirebilir = oturum.YetkisiVar(Yetki.DersDegerlendir) && (oturum.Rol != KullaniciRolu.Egitmen || kendiDersi);
        bool basladi = d.BaslangicZamani <= DateTime.Now;

        if (degerlendirebilir && basladi)
            EkDugmeEkle("Tamamla ve Değerlendir", Degerlendir, DugmeTuru.Birincil);
        if ((planlayabilir || kendiDersi) && basladi)
            EkDugmeEkle("Gelmedi", Gelmedi);
        if (planlayabilir)
        {
            EkDugmeEkle("İptal Et", IptalEt, DugmeTuru.Tehlike);
            EkDugmeEkle("Düzenle", Duzenle);
        }
        if (!basladi && degerlendirebilir)
            AciklamaEkle("Ders başladıktan sonra tamamlanıp değerlendirilebilir.");
    }

    /// <summary>Bir işlem yapıldıysa true; takvim yeniden yüklenir.</summary>
    public bool Degisti { get; private set; }

    /// <summary>Bu pencerede kaydedilecek bir alan yoktur; işlemler ek düğmelerle yapılır.</summary>
    protected override void Kaydet() { }

    /// <summary>Ders getirilir; eğitmen ve kursiyer yalnızca kendi derslerinden birini açabilir.</summary>
    private static DireksiyonDersi DersiGetir(Servisler s, int id) =>
        (s.Oturum!.Rol is KullaniciRolu.Egitmen or KullaniciRolu.Kursiyer
            ? s.Ders.KendiDerslerim()
            : s.Ders.TarihAraligindakiler(DateTime.MinValue, DateTime.MaxValue))
        .FirstOrDefault(d => d.Id == id) ?? throw new IsKuraliException("Ders bulunamadı.");

    /// <summary>Bir işlem yapıldığını bildirerek pencereyi kapatır (takvim yenilensin diye).</summary>
    private void Bitir()
    {
        Degisti = true;
        DialogResult = DialogResult.OK;
    }

    /// <summary>Dersi tamamlama ve değerlendirme penceresini açar.</summary>
    private void Degerlendir()
    {
        using var form = new DersDegerlendirmeForm(_oturum, _dersId);
        if (form.ShowDialog(this) == DialogResult.OK) Bitir();
    }

    /// <summary>Ders düzenleme penceresini açar.</summary>
    private void Duzenle()
    {
        using var form = new DersForm(_oturum, _dersId);
        if (form.ShowDialog(this) == DialogResult.OK) Bitir();
    }

    /// <summary>Onay alınırsa ders iptal edilir.</summary>
    private void IptalEt()
    {
        if (!Mesaj.Onay("Bu ders iptal edilsin mi?")) return;
        using (var s = new Servisler(_oturum)) s.Ders.DersiIptalEt(_dersId);
        Bitir();
    }

    /// <summary>Onay alınırsa ders "Gelmedi" olarak işaretlenir.</summary>
    private void Gelmedi()
    {
        if (!Mesaj.Onay("Kursiyer bu derse gelmedi olarak işaretlensin mi?")) return;
        using (var s = new Servisler(_oturum)) s.Ders.GelmediOlarakIsaretle(_dersId);
        Bitir();
    }
}

/// <summary>Dersi tamamlama: 1–5 yıldız performans puanı ve eğitmen notu (yapay zekâ değerlendirmesinde kullanılır).</summary>
public class DersDegerlendirmeForm : DiyalogFormu
{
    private readonly Oturum _oturum;
    private readonly int _dersId;
    private readonly YildizPuani _puan;
    private readonly TextBox _not;

    /// <summary>Eğitmenin dersi tamamlayıp 1-5 arası puan ve not verdiği pencere.</summary>
    public DersDegerlendirmeForm(Oturum oturum, int dersId) : base("Dersi değerlendir", "Tamamla", simge: Tema.Simgeler.Yildiz)
    {
        _oturum = oturum;
        _dersId = dersId;
        AltBaslikYaz("Kursiyerin bu dersteki performansını puanlayın ve gözlemlerinizi yazın.\n" +
                     "Notlar, kursiyerin gelişim raporunda (yapay zekâ değerlendirmesi) kullanılır.");
        _puan = AlanEkle("Performans puanı", new YildizPuani());
        _not = AlanEkle("Eğitmen notu", new TextBox
        {
            Multiline = true,
            ScrollBars = ScrollBars.None,
            MaxLength = 500,
            PlaceholderText = "Örn. Yokuş kalkışı düzeldi, paralel parkta direksiyonu geç kırıyor."
        }, yukseklik: 110);
    }

    /// <summary>Puan seçilmişse ders tamamlanır, puan ve not kaydedilir.</summary>
    protected override void Kaydet()
    {
        if (_puan.Puan == 0)
            throw new Entities.Common.DogrulamaException("Performans puanı", "Lütfen 1 ile 5 arasında bir puan verin.");
        using var servisler = new Servisler(_oturum);
        servisler.Ders.DersiTamamla(_dersId, _puan.Puan, _not.Text);
    }
}
