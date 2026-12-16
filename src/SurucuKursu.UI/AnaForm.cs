using SurucuKursu.Business;
using SurucuKursu.Business.Common;
using SurucuKursu.Entities.Enums;
using SurucuKursu.UI.Ekranlar;
using SurucuKursu.UI.Formlar;
using SurucuKursu.UI.Ortak;

namespace SurucuKursu.UI;

/// <summary>
/// Giriş sonrası açılan ana pencere: solda yan menü, üstte başlık çubuğu, ortada seçili ekran.
/// Menüde yalnızca kullanıcının rolünün yetkili olduğu ekranlar görünür (YetkiMatrisi).
/// DevExpress'e geçildiğinde Form yerine RibbonForm veya FluentDesignForm, yan menü yerine AccordionControl,
/// ekran alanı yerine NavigationFrame veya DocumentManager kullanılacaktır.
/// </summary>
public class AnaForm : Form
{
    /// <summary>
    /// Bir menü öğesi: hangi grupta, hangi başlık ve simgeyle, kimlere görünür ve hangi ekranı açar.
    /// Olustur boşsa ekran henüz yazılmamıştır; yer tutucu sayfa gösterilir.
    /// </summary>
    private sealed record EkranTanimi(string Grup, string Baslik, string Simge, Func<Oturum, bool> Gorunur,
                                      Func<Oturum, Control>? Olustur = null);

    private const string AnaSayfaBasligi = "Ana Sayfa";

    // Ekran planı (PLAN.md, "Ekranlar" bölümü). Ekranlar yazıldıkça burada ilgili sayfa bağlanır.
    private static readonly EkranTanimi[] Ekranlar =
    {
        new("Kurs", "Kursiyerler", Tema.Simgeler.Kisiler, o => o.YetkisiVar(Yetki.KursiyerGoruntule), o => new KursiyerlerSayfasi(o)),
        new("Kurs", "Ders Takvimi", Tema.Simgeler.Takvim, o => o.YetkisiVar(Yetki.DersGoruntule), o => new DersTakvimiSayfasi(o, sadeceKendi: false)),
        new("Kurs", "Derslerim", Tema.Simgeler.Takvim, o => o.Rol == KullaniciRolu.Egitmen, o => new DersTakvimiSayfasi(o, sadeceKendi: true)),
        new("Kurs", "Sınavlar", Tema.Simgeler.Mezuniyet, o => o.YetkisiVar(Yetki.SinavGoruntule), o => new SinavlarSayfasi(o, sadeceKendi: false)),
        new("Kurs", "Ödemeler", Tema.Simgeler.Para, o => o.YetkisiVar(Yetki.OdemeGoruntule), o => new OdemelerSayfasi(o)),
        new("Kurs", "Kursiyer Panelim", Tema.Simgeler.Kisi, o => o.Rol == KullaniciRolu.Kursiyer, o => new KursiyerPanelimSayfasi(o)),
        new("Kurs", "Ödemelerim", Tema.Simgeler.Para, o => o.Rol == KullaniciRolu.Kursiyer, o => new OdemelerimSayfasi(o)),
        new("Kurs", "Sınavlarım", Tema.Simgeler.Mezuniyet, o => o.Rol == KullaniciRolu.Kursiyer, o => new SinavlarSayfasi(o, sadeceKendi: true)),

        new("Tanımlar", "Eğitmenler", Tema.Simgeler.Kisi, o => o.YetkisiVar(Yetki.TanimGoruntule), o => new EgitmenlerSayfasi(o)),
        new("Tanımlar", "Araçlar", Tema.Simgeler.Araba, o => o.YetkisiVar(Yetki.TanimGoruntule), o => new AraclarSayfasi(o)),
        new("Tanımlar", "Ehliyet Sınıfları", Tema.Simgeler.Kitap, o => o.YetkisiVar(Yetki.TanimGoruntule), o => new EhliyetSiniflariSayfasi(o)),

        new("Yapay Zekâ", "Trafik Asistanı", Tema.Simgeler.Sohbet, o => o.YetkisiVar(Yetki.AiTrafikAsistani), o => new TrafikAsistaniSayfasi(o)),
        new("Yapay Zekâ", "Kursiyer Değerlendirme", Tema.Simgeler.Robot, o => o.YetkisiVar(Yetki.AiKursiyerDegerlendirme), o => new KursiyerDegerlendirmeSayfasi(o)),

        new("Raporlar", "Dashboard", Tema.Simgeler.Grafik, o => o.YetkisiVar(Yetki.RaporGoruntule), o => new DashboardSayfasi(o)),
        new("Raporlar", "Raporlar", Tema.Simgeler.Belge, o => o.YetkisiVar(Yetki.RaporGoruntule), o => new RaporlarSayfasi(o)),

        new("Yönetim", "Kullanıcılar", Tema.Simgeler.Yonetici, o => o.YetkisiVar(Yetki.KullaniciYonet), o => new KullanicilarSayfasi(o)),
    };

    private readonly Oturum _oturum;
    private readonly Panel _icerik;
    private readonly Label _sayfaBasligi;
    private readonly Label _sayfaGrubu;
    private readonly Dictionary<string, Control> _acikSayfalar = new();
    private readonly List<MenuDugmesi> _menuDugmeleri = new();
    private readonly ToolTip _ipuclari = new();
    private readonly System.Windows.Forms.Timer _hatirlatmaZamanlayicisi = new() { Interval = 30 * 60 * 1000 };   // 30 dakika
    private bool _hatirlatmaSuruyor;

    /// <summary>Ana pencere kurulur: üstte başlık çubuğu, solda yan menü, ortada sayfa alanı; açılışta ana sayfa gösterilir.</summary>
    public AnaForm(Oturum oturum)
    {
        _oturum = oturum;

        Text = "KursPilot – Sürücü Kursu Yönetim Sistemi";
        Size = new Size(1400, 880);
        MinimumSize = new Size(1080, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Font = Tema.Govde;
        BackColor = Tema.Arkaplan;

        // --- Başlık çubuğu ---
        _sayfaGrubu = new Label { AutoSize = true, ForeColor = Tema.SolukYazi, Font = Tema.Kucuk, Location = new Point(28, 14) };
        _sayfaBasligi = new Label { AutoSize = true, ForeColor = Tema.Yazi, Font = Tema.Baslik, Location = new Point(25, 32) };
        var tarih = new Label
        {
            AutoSize = true,
            Text = DateTime.Today.ToString("d MMMM yyyy, dddd"),
            ForeColor = Tema.SolukYazi,
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        var baslikCubugu = new Panel { Dock = DockStyle.Top, Height = 82, BackColor = Tema.Kart };
        baslikCubugu.Controls.AddRange(new Control[] { _sayfaGrubu, _sayfaBasligi, tarih });
        baslikCubugu.Paint += (_, e) =>
        {
            using var kalem = new Pen(Tema.Kenar);
            e.Graphics.DrawLine(kalem, 0, baslikCubugu.Height - 1, baslikCubugu.Width, baslikCubugu.Height - 1);
        };
        baslikCubugu.Resize += (_, _) => tarih.Location = new Point(baslikCubugu.Width - tarih.Width - 28, 34);

        _icerik = new Panel { Dock = DockStyle.Fill, Padding = new Padding(28, 24, 28, 24), BackColor = Tema.Arkaplan };

        var anaAlan = new Panel { Dock = DockStyle.Fill };
        anaAlan.Controls.Add(_icerik);
        anaAlan.Controls.Add(baslikCubugu);

        Controls.Add(anaAlan);
        Controls.Add(YanMenuOlustur());

        AnaSayfayiAc();
        HatirlatmalariBaslat();
    }

    // ---------- Ders hatırlatma e-postaları ----------

    /// <summary>
    /// Ders planlayabilen roller (yönetici, sekreter) uygulamayı açık tuttuğu sürece, açılıştan kısa süre sonra ve
    /// ardından her 30 dakikada bir, yaklaşan derslerin kursiyerlerine hatırlatma e-postası gönderilir.
    /// </summary>
    private void HatirlatmalariBaslat()
    {
        if (!_oturum.YetkisiVar(Yetki.DersPlanla))
            return;

        _hatirlatmaZamanlayicisi.Tick += (_, _) => HatirlatmalariGonder();
        _hatirlatmaZamanlayicisi.Start();
        Shown += (_, _) => HatirlatmalariGonder();
    }

    /// <summary>
    /// Gönderim arka planda yapılır; e-postalar gönderilirken pencere donmaz. Önceki tur bitmeden yenisi başlamaz.
    /// Hatırlatma, kullanıcının o anki işini bölmemesi için mesaj göstermez; gönderilemeyen e-postalar sonraki turda tekrar denenir.
    /// </summary>
    private async void HatirlatmalariGonder()
    {
        if (_hatirlatmaSuruyor)
            return;

        _hatirlatmaSuruyor = true;
        try
        {
            await Task.Run(() =>
            {
                using var servisler = new Servisler(_oturum);
                servisler.Hatirlatma.YaklasanDersleriHatirlat(DateTime.Now);
            });
        }
        catch (Exception)
        {
            // Bağlantı yoksa veya veritabanı meşgulse bu tur atlanır
        }
        finally
        {
            _hatirlatmaSuruyor = false;
        }
    }

    /// <summary>Pencere kapanırken hatırlatma zamanlayıcısı durdurulur.</summary>
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _hatirlatmaZamanlayicisi.Dispose();
        base.OnFormClosed(e);
    }

    /// <summary>Kullanıcı "Oturumu Kapat" dediyse true; Program giriş ekranına geri döner.</summary>
    public bool OturumKapatildi { get; private set; }

    // ---------- Yan menü ----------

    /// <summary>Yan menü: üstte logo, ortada menü öğeleri, altta kullanıcı kartı.</summary>
    private Panel YanMenuOlustur()
    {
        var yanMenu = new Panel { Dock = DockStyle.Left, Width = 256, BackColor = Tema.YanMenu };
        yanMenu.Controls.Add(MenuListesi());
        yanMenu.Controls.Add(Logo());
        yanMenu.Controls.Add(KullaniciKarti());
        return yanMenu;
    }

    /// <summary>Yan menünün en üstündeki logo ve uygulama adı.</summary>
    private static Panel Logo()
    {
        var logo = new Panel { Dock = DockStyle.Top, Height = 80, BackColor = Tema.YanMenu };
        var simge = new Label
        {
            Text = Tema.Simgeler.Araba,
            Font = Tema.Simge(14F),
            ForeColor = Color.White,
            BackColor = Tema.Birincil,
            TextAlign = ContentAlignment.MiddleCenter,
            Size = new Size(40, 40),
            Location = new Point(22, 21)
        };
        var ad = new Label { Text = "KursPilot", Font = new Font(Tema.YaziAilesi + " Semibold", 15F), ForeColor = Color.White, AutoSize = true, Location = new Point(70, 20) };
        var altYazi = new Label { Text = "Sürücü kursu yönetimi", Font = Tema.Kucuk, ForeColor = Tema.YanMenuBaslik, AutoSize = true, Location = new Point(72, 46) };
        logo.Controls.AddRange(new Control[] { simge, ad, altYazi });
        return logo;
    }

    /// <summary>Ana Sayfa ve rolün görebildiği ekranlar, gruplarının başlıklarıyla birlikte.</summary>
    private FlowLayoutPanel MenuListesi()
    {
        var liste = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = Tema.YanMenu,
            Padding = new Padding(0, 4, 0, 8)
        };
        liste.Controls.Add(MenuOgesi(Tema.Simgeler.AnaSayfa, AnaSayfaBasligi, AnaSayfayiAc));

        foreach (var grup in Ekranlar.Where(e => e.Gorunur(_oturum)).GroupBy(e => e.Grup))
        {
            liste.Controls.Add(new Label
            {
                Text = grup.Key.ToUpper(new System.Globalization.CultureInfo("tr-TR")),
                Font = Tema.KucukKalin,
                ForeColor = Tema.YanMenuBaslik,
                AutoSize = false,
                Size = new Size(MenuGenisligi, 30),
                Padding = new Padding(24, 11, 0, 0),
                Margin = new Padding(0)
            });
            foreach (EkranTanimi ekran in grup)
                liste.Controls.Add(MenuOgesi(ekran.Simge, ekran.Baslik, () => EkranAc(ekran)));
        }
        return liste;
    }

    /// <summary>Kullanıcı kartı: avatar, ad ve rol; sağında şifre değiştirme ve oturum kapatma simgeleri.</summary>
    private Panel KullaniciKarti()
    {
        var kullanici = new Panel { Dock = DockStyle.Bottom, Height = 74, BackColor = Tema.YanMenu };
        kullanici.Paint += (_, e) =>
        {
            using var kalem = new Pen(Tema.YanMenuUzeri);
            e.Graphics.DrawLine(kalem, 16, 0, kullanici.Width - 16, 0);
        };
        var avatar = new AvatarDaire(_oturum.GorunenAd) { Location = new Point(18, 17) };
        var ad = new Label { Text = _oturum.GorunenAd, ForeColor = Color.White, Font = Tema.GovdeKalin, AutoSize = false, Size = new Size(114, 22), Location = new Point(66, 16), AutoEllipsis = true };
        var rol = new Label { Text = _oturum.RolAdi, ForeColor = Tema.YanMenuBaslik, Font = Tema.Kucuk, AutoSize = true, Location = new Point(66, 38) };
        Label sifre = SimgeDugmesi(Tema.Simgeler.Anahtar, "Şifremi değiştir", new Point(184, 22), SifreDegistir);
        Label cikis = SimgeDugmesi(Tema.Simgeler.Cikis, "Oturumu kapat", new Point(218, 22), OturumuKapat);
        kullanici.Controls.AddRange(new Control[] { avatar, ad, rol, sifre, cikis });
        return kullanici;
    }

    /// <summary>Yan menü öğelerinin genişliği. Dikey kaydırma çubuğu çıktığında yatay çubuk oluşmaması için panelden dardır.</summary>
    private const int MenuGenisligi = 236;

    /// <summary>Yan menüye tıklanınca verilen ekranı açan bir düğme ekler.</summary>
    private MenuDugmesi MenuOgesi(string simge, string baslik, Action tiklaninca)
    {
        var dugme = new MenuDugmesi(simge, baslik) { Dock = DockStyle.None, Width = MenuGenisligi, Height = 40, Margin = new Padding(0) };
        dugme.Click += (_, _) => tiklaninca();
        _menuDugmeleri.Add(dugme);
        return dugme;
    }

    /// <summary>Üzerine gelince açıklaması görünen, tıklanabilir simge.</summary>
    private Label SimgeDugmesi(string simge, string aciklama, Point konum, Action tiklaninca)
    {
        var etiket = new Label
        {
            Text = simge,
            Font = Tema.Simge(12F),
            ForeColor = Tema.YanMenuYazi,
            Size = new Size(30, 30),
            TextAlign = ContentAlignment.MiddleCenter,
            Location = konum,
            Cursor = Cursors.Hand
        };
        _ipuclari.SetToolTip(etiket, aciklama);
        etiket.MouseEnter += (_, _) => etiket.BackColor = Tema.YanMenuUzeri;
        etiket.MouseLeave += (_, _) => etiket.BackColor = Tema.YanMenu;
        etiket.Click += (_, _) => tiklaninca();
        return etiket;
    }

    // ---------- Sayfa gösterimi ----------

    /// <summary>Role göre içeriği değişen ana sayfayı açar.</summary>
    private void AnaSayfayiAc() =>
        SayfaGoster("Genel bakış", AnaSayfaBasligi, () => new AnaSayfa(_oturum, EkranAcBasligaGore));

    /// <summary>Menüde seçilen ekranı açar; ekran henüz yazılmadıysa yer tutucu sayfa gösterilir.</summary>
    private void EkranAc(EkranTanimi ekran) =>
        SayfaGoster(ekran.Grup, ekran.Baslik, () => ekran.Olustur?.Invoke(_oturum) ?? YapimAsamasinda(ekran));

    /// <summary>Ana sayfadaki kısayollar ekranları başlıklarıyla açar.</summary>
    private void EkranAcBasligaGore(string baslik)
    {
        EkranTanimi? ekran = Ekranlar.FirstOrDefault(e => e.Baslik == baslik && e.Gorunur(_oturum));
        if (ekran is not null)
            EkranAc(ekran);
    }

    /// <summary>Sayfa daha önce açıldıysa aynısını gösterir (arama/seçim korunur), yoksa oluşturur.</summary>
    private void SayfaGoster(string grup, string baslik, Func<Control> olustur)
    {
        try
        {
            if (!_acikSayfalar.TryGetValue(baslik, out Control? sayfa))
            {
                sayfa = olustur();
                sayfa.Dock = DockStyle.Fill;
                _acikSayfalar[baslik] = sayfa;
            }

            _icerik.SuspendLayout();
            _icerik.Controls.Clear();
            _icerik.Controls.Add(sayfa);
            _icerik.ResumeLayout();

            _sayfaGrubu.Text = grup;
            _sayfaBasligi.Text = baslik;
            foreach (MenuDugmesi d in _menuDugmeleri)
                d.Secili = d.Text == baslik;
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }

    /// <summary>Henüz yazılmamış ekranlar için "bir sonraki adımda eklenecek" sayfası.</summary>
    private static Control YapimAsamasinda(EkranTanimi ekran)
    {
        var kart = new KartPanel { Dock = DockStyle.Fill, Padding = new Padding(40) };
        var simge = Cizim.SimgeEtiketi(ekran.Simge, 36F, Tema.BirincilAcik);
        simge.BackColor = Tema.Kart;
        simge.Location = new Point(40, 40);
        var baslik = new Label { Text = ekran.Baslik, Font = Tema.AltBaslik, ForeColor = Tema.Yazi, AutoSize = true, Location = new Point(40, 110), BackColor = Tema.Kart };
        var aciklama = new Label { Text = "Bu ekran bir sonraki adımda eklenecek.", ForeColor = Tema.SolukYazi, AutoSize = true, Location = new Point(40, 142), BackColor = Tema.Kart };
        kart.Controls.AddRange(new Control[] { simge, baslik, aciklama });
        return kart;
    }

    // ---------- Hesap ----------

    /// <summary>Şifre değiştirme penceresini açar.</summary>
    private void SifreDegistir()
    {
        using var form = new SifreDegistirForm(_oturum);
        if (form.ShowDialog(this) == DialogResult.OK)
            Mesaj.Bilgi("Şifreniz değiştirildi.");
    }

    /// <summary>Onay alınırsa oturum kapatılır ve giriş ekranına dönülür.</summary>
    private void OturumuKapat()
    {
        if (!Mesaj.Onay("Oturumu kapatmak istiyor musunuz?"))
            return;
        OturumKapatildi = true;
        Close();
    }
}
