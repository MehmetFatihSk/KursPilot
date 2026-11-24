using SurucuKursu.Business;
using SurucuKursu.Business.Common;
using SurucuKursu.Entities.Entities;
using SurucuKursu.Entities.Enums;
using SurucuKursu.UI.Ortak;

namespace SurucuKursu.UI.Ekranlar;

/// <summary>
/// Girişten sonra açılan, role göre içeriği değişen ana sayfa:
///  • Yönetici / Sekreter: kursun özeti (aktif kursiyer, bugünkü dersler, bakımı gelen araç, alacak)
///  • Eğitmen: kendi dersleri (bugün, bu hafta, tamamlanan)
///  • Kursiyer: kendi ilerlemesi (direksiyon saati, borç, sınavlar, sıradaki ders)
/// Altta yaklaşan dersler ve rolün açabildiği ekranlara kısayollar bulunur.
/// </summary>
public class AnaSayfa : UserControl
{
    private readonly Oturum _oturum;
    private readonly Action<string> _ekranAc;
    private const int Bosluk = 16;
    private const int EnDarKutucuk = 220;

    private readonly KartPanel? _karsilama;
    private readonly List<KartPanel> _kutucuklar = new();
    private KartPanel? _dersListesi;
    private KartPanel? _kisayollar;

    public AnaSayfa(Oturum oturum, Action<string> ekranAc)
    {
        _oturum = oturum;
        _ekranAc = ekranAc;
        BackColor = Tema.Arkaplan;
        Font = Tema.Govde;
        AutoScroll = true;

        _karsilama = KarsilamaKarti();
        Controls.Add(_karsilama);
    }

    /// <summary>
    /// Kartları pencere genişliğine göre yerleştirir: kutucuklar sığdığı kadar yan yana,
    /// ders listesi ve kısayollar genişse yan yana, darsa alt alta.
    /// </summary>
    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (_yerlesiyor) return;
        _yerlesiyor = true;
        try { Yerlestir(); }
        finally { _yerlesiyor = false; }
    }

    private bool _yerlesiyor;

    private void Yerlestir()
    {
        // Kaydırma çubuğunun yeri hep ayrılır; çubuk görünüp kaybolunca genişlik değişip
        // yerleşim kendini sonsuza dek yeniden tetiklemesin
        int genislik = Width - SystemInformation.VerticalScrollBarWidth - 4;
        // Yapıcı metot bitmeden de (AutoScroll ayarlanırken) yerleşim çağrılabilir; kart henüz yoksa bekle
        if (genislik <= 0 || _karsilama is null) return;
        int x0 = AutoScrollPosition.X, y = AutoScrollPosition.Y;

        _karsilama!.Bounds = new Rectangle(x0, y, genislik, 96);
        y += 96 + Bosluk;

        if (_kutucuklar.Count > 0)
        {
            int sutun = Math.Clamp((genislik + Bosluk) / (EnDarKutucuk + Bosluk), 1, _kutucuklar.Count);
            int kutuGenisligi = (genislik - Bosluk * (sutun - 1)) / sutun;
            for (int i = 0; i < _kutucuklar.Count; i++)
                _kutucuklar[i].Bounds = new Rectangle(x0 + i % sutun * (kutuGenisligi + Bosluk),
                                                      y + i / sutun * (124 + Bosluk), kutuGenisligi, 124);
            y += ((_kutucuklar.Count + sutun - 1) / sutun) * (124 + Bosluk);
        }

        if (_dersListesi is not null && _kisayollar is not null)
        {
            const int kisayolGenisligi = 340;
            if (genislik >= 760)
            {
                int yukseklik = Math.Max(_dersListesi.Height, _kisayollar.Height);
                _dersListesi.Bounds = new Rectangle(x0, y, genislik - kisayolGenisligi - Bosluk, yukseklik);
                _kisayollar.Bounds = new Rectangle(x0 + genislik - kisayolGenisligi, y, kisayolGenisligi, yukseklik);
                y += yukseklik;
            }
            else
            {
                _dersListesi.Bounds = new Rectangle(x0, y, genislik, _dersListesi.Height);
                y += _dersListesi.Height + Bosluk;
                _kisayollar.Bounds = new Rectangle(x0, y, genislik, _kisayollar.Height);
                y += _kisayollar.Height;
            }
        }

        var gereken = new Size(0, y - AutoScrollPosition.Y + 8);
        if (AutoScrollMinSize != gereken)
            AutoScrollMinSize = gereken;
    }

    /// <summary>Bir düğmeye odaklanınca sayfanın kendiliğinden aşağı kaymasını engeller.</summary>
    protected override Point ScrollToControl(Control activeControl) => DisplayRectangle.Location;

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        try
        {
            using var servisler = new Servisler(_oturum);
            switch (_oturum.Rol)
            {
                case KullaniciRolu.Kursiyer: KursiyerOzeti(servisler); break;
                case KullaniciRolu.Egitmen: EgitmenOzeti(servisler); break;
                default: KursOzeti(servisler); break;
            }
            _kisayollar = Kisayollar();
            Controls.Add(_kisayollar);
            PerformLayout();
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }

    // ---------- Role göre içerik ----------

    private void KursOzeti(Servisler s)
    {
        List<Kursiyer> kursiyerler = s.Kursiyer.Listele();
        List<DireksiyonDersi> bugun = s.Ders.TarihAraligindakiler(DateTime.Today, DateTime.Today.AddDays(1));
        int aktif = kursiyerler.Count(k => k.Durum is KursiyerDurumu.Aktif or KursiyerDurumu.SinavAsamasinda);
        decimal alacak = kursiyerler.Where(k => k.Durum != KursiyerDurumu.Ayrildi).Sum(k => Math.Max(0, k.KalanBorc));

        Kutucuk(Tema.Simgeler.Kisiler, Tema.Birincil, aktif.ToString(), "Aktif kursiyer", $"Toplam {kursiyerler.Count} kayıt");
        Kutucuk(Tema.Simgeler.Takvim, Tema.Mor, bugun.Count.ToString(), "Bugünkü ders",
                $"{bugun.Count(d => d.Durum == DersDurumu.Tamamlandi)} tamamlandı");
        Kutucuk(Tema.Simgeler.Araba, Tema.Uyari, s.Arac.BakimiGelenAraclar().Count.ToString(), "Bakımı gelen araç", "Son bakımı 6 aydan eski");
        if (_oturum.YetkisiVar(Yetki.RaporGoruntule))
        {
            var ayBasi = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            Kutucuk(Tema.Simgeler.Para, Tema.Basari, Metinler.Para(s.Odeme.ToplamTahsilat(ayBasi, ayBasi.AddMonths(1))),
                    "Bu ayki tahsilat", $"Bekleyen alacak: {Metinler.Para(alacak)}");
        }

        DersListesiEkle("Bugünkü dersler", bugun, d => $"{d.Kursiyer?.AdSoyad}  ·  {d.Egitmen?.AdSoyad}",
                                      "Bugün planlanmış ders yok.");
    }

    private void EgitmenOzeti(Servisler s)
    {
        List<DireksiyonDersi> dersler = s.Ders.KendiDerslerim();
        DateTime haftaSonu = DateTime.Today.AddDays(7);
        var bugun = dersler.Where(d => d.BaslangicZamani.Date == DateTime.Today).ToList();
        var yaklasan = dersler.Where(d => d.Durum == DersDurumu.Planlandi && d.BaslangicZamani >= DateTime.Now).ToList();

        Kutucuk(Tema.Simgeler.Takvim, Tema.Birincil, bugun.Count.ToString(), "Bugünkü dersim", "Planlanan ve tamamlanan");
        Kutucuk(Tema.Simgeler.Saat, Tema.Mor, yaklasan.Count(d => d.BaslangicZamani < haftaSonu).ToString(), "Önümüzdeki 7 gün", "Planlı ders");
        Kutucuk(Tema.Simgeler.Mezuniyet, Tema.Basari, dersler.Count(d => d.Durum == DersDurumu.Tamamlandi).ToString(), "Tamamlanan ders", "Toplam");
        Kutucuk(Tema.Simgeler.Kisiler, Tema.Uyari, dersler.Select(d => d.KursiyerId).Distinct().Count().ToString(), "Kursiyerim", "Ders verdiğim");

        DersListesiEkle("Yaklaşan derslerim", yaklasan, d => $"{d.Kursiyer?.AdSoyad}  ·  {d.Arac?.Plaka}",
                                      "Planlanmış dersiniz yok.");
    }

    private void KursiyerOzeti(Servisler s)
    {
        Kursiyer k = s.Kursiyer.KendiBilgilerim();
        int gereken = k.EhliyetSinifi?.GerekliDireksiyonSaati ?? 0;
        var yaklasan = k.Dersler.Where(d => d.Durum == DersDurumu.Planlandi && d.BaslangicZamani >= DateTime.Now)
                                .OrderBy(d => d.BaslangicZamani).ToList();

        Kutucuk(Tema.Simgeler.Araba, Tema.Birincil, $"{k.TamamlananDireksiyonSaati:0.#} / {gereken}", "Direksiyon saati",
                k.TamamlananDireksiyonSaati >= gereken ? "Tamamlandı" : $"{gereken - k.TamamlananDireksiyonSaati:0.#} saat kaldı");
        Kutucuk(Tema.Simgeler.Para, k.KalanBorc > 0 ? Tema.Uyari : Tema.Basari, Metinler.Para(Math.Max(0, k.KalanBorc)), "Kalan borç",
                $"Ödenen: {Metinler.Para(k.ToplamOdenen)}");
        Kutucuk(Tema.Simgeler.Mezuniyet, Tema.Mor, SinavDurumu(k.Sinavlar.OfType<TeorikSinav>()), "Teorik sınav", "Son sonuç");
        Kutucuk(Tema.Simgeler.Takvim, Tema.Basari, yaklasan.FirstOrDefault()?.BaslangicZamani.ToString("dd MMM HH:mm") ?? "—",
                "Sıradaki ders", yaklasan.FirstOrDefault()?.Egitmen?.AdSoyad ?? "Planlı ders yok");

        DersListesiEkle("Yaklaşan derslerim", yaklasan, d => $"{d.Egitmen?.AdSoyad}  ·  {d.Arac?.Plaka}",
                                      "Planlanmış dersiniz yok.");
    }

    private static string SinavDurumu(IEnumerable<Sinav> sinavlar) =>
        sinavlar.OrderBy(x => x.Tarih).LastOrDefault() is { } son ? son.SonucMetni : "Girmedi";

    // ---------- Görsel parçalar ----------

    private KartPanel KarsilamaKarti()
    {
        string selam = DateTime.Now.Hour switch { < 12 => "Günaydın", < 18 => "İyi günler", _ => "İyi akşamlar" };
        string ilkAd = _oturum.GorunenAd.Split(' ')[0];
        string aciklama = _oturum.Rol switch
        {
            KullaniciRolu.Kursiyer => "Ehliyet yolculuğundaki ilerlemeniz aşağıda.",
            KullaniciRolu.Egitmen => "Derslerinizin özeti aşağıda.",
            _ => "Kursunuzun bugünkü özeti aşağıda."
        };

        var kart = new KartPanel { Dock = DockStyle.Top, Height = 96, BackColor = Tema.Birincil, KenarRengi = Tema.Birincil, Padding = new Padding(24) };
        kart.Controls.Add(new Label { Text = $"{selam}, {ilkAd}", Font = Tema.Baslik, ForeColor = Color.White, AutoSize = true, Location = new Point(24, 16), BackColor = Tema.Birincil });
        kart.Controls.Add(new Label { Text = aciklama, ForeColor = Tema.BirincilAcik, AutoSize = true, Location = new Point(27, 56), BackColor = Tema.Birincil });

        var rozet = new Label
        {
            Text = _oturum.RolAdi,
            Font = Tema.KucukKalin,
            ForeColor = Tema.Birincil,
            BackColor = Color.White,
            AutoSize = true,
            Padding = new Padding(10, 4, 10, 4),
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        kart.Controls.Add(rozet);
        kart.Resize += (_, _) => rozet.Location = new Point(kart.Width - rozet.Width - 24, 34);
        return kart;
    }

    /// <summary>Simge + büyük değer + açıklama içeren özet kutucuğu.</summary>
    private void Kutucuk(string simge, Color renk, string deger, string baslik, string altMetin)
    {
        var kart = new KartPanel { Size = new Size(262, 124), Margin = new Padding(0, 16, 16, 0), Padding = new Padding(18) };

        var daire = new Label
        {
            Text = simge,
            Font = Tema.Simge(13F),
            ForeColor = renk,
            BackColor = Tema.AcikTon(renk),
            TextAlign = ContentAlignment.MiddleCenter,
            Size = new Size(40, 40),
            Location = new Point(18, 18)
        };
        var baslikEtiketi = new Label { Text = baslik, ForeColor = Tema.SolukYazi, Font = Tema.KucukKalin, AutoSize = true, Location = new Point(68, 20), BackColor = Tema.Kart };
        var degerEtiketi = new Label { Text = deger, Font = Tema.BuyukSayi, ForeColor = Tema.Yazi, AutoSize = true, Location = new Point(64, 38), BackColor = Tema.Kart };
        var alt = new Label { Text = altMetin, ForeColor = Tema.SolukYazi, Font = Tema.Kucuk, AutoSize = false, Size = new Size(230, 20), Location = new Point(18, 92), AutoEllipsis = true, BackColor = Tema.Kart };

        kart.Controls.AddRange(new Control[] { daire, baslikEtiketi, degerEtiketi, alt });
        _kutucuklar.Add(kart);
        Controls.Add(kart);
    }

    private void DersListesiEkle(string baslik, List<DireksiyonDersi> dersler, Func<DireksiyonDersi, string> aciklama, string bosMetin)
    {
        _dersListesi = DersListesi(baslik, dersler, aciklama, bosMetin);
        Controls.Add(_dersListesi);
    }

    /// <summary>Saat – kişi – durum satırlarından oluşan ders listesi kartı (en fazla 6 ders).</summary>
    private static KartPanel DersListesi(string baslik, List<DireksiyonDersi> dersler, Func<DireksiyonDersi, string> aciklama, string bosMetin)
    {
        // Satırlar kartın genişliğine göre uzar (Anchor); durum rozeti hep sağda kalır
        var kart = new KartPanel { Size = new Size(650, 380), Padding = new Padding(20) };
        kart.Controls.Add(new Label { Text = baslik, Font = Tema.AltBaslik, ForeColor = Tema.Yazi, AutoSize = true, Location = new Point(20, 18), BackColor = Tema.Kart });

        if (dersler.Count == 0)
        {
            kart.Controls.Add(new Label { Text = bosMetin, ForeColor = Tema.SolukYazi, AutoSize = true, Location = new Point(20, 64), BackColor = Tema.Kart });
            return kart;
        }

        int y = 58;
        foreach (DireksiyonDersi d in dersler.OrderBy(d => d.BaslangicZamani).Take(6))
        {
            var satir = new Panel
            {
                Location = new Point(20, y),
                Size = new Size(610, 48),
                BackColor = Tema.Kart,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            satir.Resize += (_, _) => satir.Invalidate();
            satir.Paint += (_, e) =>
            {
                using var kalem = new Pen(Tema.Kenar);
                e.Graphics.DrawLine(kalem, 0, satir.Height - 1, satir.Width, satir.Height - 1);
            };
            satir.Controls.Add(new Label { Text = d.BaslangicZamani.ToString("HH:mm"), Font = Tema.GovdeKalin, ForeColor = Tema.Birincil, AutoSize = true, Location = new Point(0, 4) });
            satir.Controls.Add(new Label { Text = d.BaslangicZamani.ToString("dd MMM"), Font = Tema.Kucuk, ForeColor = Tema.SolukYazi, AutoSize = true, Location = new Point(0, 24) });
            satir.Controls.Add(new Label
            {
                Text = aciklama(d),
                ForeColor = Tema.Yazi,
                AutoSize = false,
                Size = new Size(400, 22),
                Location = new Point(76, 13),
                AutoEllipsis = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            });

            (string durum, Color renk) = d.Durum switch
            {
                DersDurumu.Tamamlandi => ("Tamamlandı", Tema.Basari),
                DersDurumu.IptalEdildi => ("İptal", Tema.Gri),
                DersDurumu.Gelmedi => ("Gelmedi", Tema.Tehlike),
                _ => ("Planlandı", Tema.Birincil)
            };
            satir.Controls.Add(new Label
            {
                Text = durum,
                Font = Tema.KucukKalin,
                ForeColor = renk,
                BackColor = Tema.AcikTon(renk),
                AutoSize = true,
                Padding = new Padding(8, 3, 8, 3),
                Location = new Point(500, 11),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            });

            kart.Controls.Add(satir);
            y += 50;
        }
        return kart;
    }

    /// <summary>Rolün açabildiği ekranlara büyük düğmeler.</summary>
    private KartPanel Kisayollar()
    {
        string[] hedefler = _oturum.Rol switch
        {
            KullaniciRolu.Kursiyer => new[] { "Ödemelerim", "Sınavlarım", "Kursiyer Panelim", "Trafik Asistanı" },
            KullaniciRolu.Egitmen => new[] { "Derslerim", "Kursiyerler", "Kursiyer Değerlendirme", "Trafik Asistanı" },
            _ => new[] { "Kursiyerler", "Ders Takvimi", "Ödemeler", "Sınavlar", "Araçlar", "Trafik Asistanı" }
        };

        // Ders listesiyle aynı yükseklikte olsun diye en az 380 piksel
        var kart = new KartPanel { Size = new Size(340, Math.Max(380, 70 + hedefler.Length * 52)), Padding = new Padding(20) };
        kart.Controls.Add(new Label { Text = "Hızlı erişim", Font = Tema.AltBaslik, ForeColor = Tema.Yazi, AutoSize = true, Location = new Point(20, 18), BackColor = Tema.Kart });

        int y = 60;
        foreach (string hedef in hedefler)
        {
            Button dugme = Tema.YeniDugme(hedef + "   →", DugmeTuru.Ikincil);
            dugme.AutoSize = false;
            dugme.Size = new Size(300, 44);
            dugme.TextAlign = ContentAlignment.MiddleLeft;
            dugme.Location = new Point(20, y);
            dugme.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            dugme.Click += (_, _) => _ekranAc(hedef);
            kart.Controls.Add(dugme);
            y += 52;
        }
        return kart;
    }
}
