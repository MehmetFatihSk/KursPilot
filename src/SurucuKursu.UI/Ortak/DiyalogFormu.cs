using SurucuKursu.Entities.Common;

namespace SurucuKursu.UI.Ortak;

/// <summary>
/// Veri giriş pencerelerinin (giriş, ilk kurulum, kursiyer/eğitmen/araç kartları...) ortak atası.
/// Başlık, "etiket üstte – kutu altta" alan düzeni ve Kaydet/İptal düğmelerini hazır verir;
/// alt sınıf yalnızca alanlarını ekler ve <see cref="Kaydet"/> metodunu yazar (Template Method).
/// markali = true ise solda uygulama logosunun bulunduğu renkli panel gösterilir (giriş ekranları).
/// DevExpress'e geçildiğinde bu sınıf XtraForm + LayoutControl'e dönüşecek.
/// </summary>
public abstract class DiyalogFormu : Form
{
    private const int AlanGenisligi = 300;

    private readonly TableLayoutPanel _alanTablosu;
    private readonly int _sutunSayisi;

    /// <summary>Alan tablosunda sıradaki hücrenin numarası (hangi sütunda olduğunu bilmek için).</summary>
    private int _konum;

    /// <summary>Etiket adına göre kutular. Doğrulama hatasında ilgili kutuya odaklanmak için kullanılır.</summary>
    private readonly Dictionary<string, Control> _alanlar = new();

    protected readonly Button TamamDugmesi;
    protected readonly Button IptalDugmesi;
    private readonly Label _altBaslik;

    /// <param name="simge">Başlık bandındaki simge (Tema.Simgeler); markalı pencerelerde kullanılmaz.</param>
    /// <param name="simgeRengi">Simge kutusunun rengi; verilmezse mavi.</param>
    protected DiyalogFormu(string baslik, string tamamMetni = "Kaydet", int sutunSayisi = 1, bool markali = false,
                           string? simge = null, Color? simgeRengi = null)
    {
        _sutunSayisi = sutunSayisi;
        int alanlarGenisligi = AlanGenisligi * sutunSayisi + 16 * (sutunSayisi - 1);

        // Windows'un standart çerçevesi yerine uygulamanın kendi çerçevesi (ince kenarlık + gölge)
        Text = baslik;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = markali;            // yalnızca giriş ekranları görev çubuğunda görünür
        StartPosition = FormStartPosition.CenterScreen;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BackColor = Color.FromArgb(203, 213, 225);   // 1 piksellik kenarlık rengi (Padding = 1)
        Padding = new Padding(1);
        Font = Tema.Govde;

        // --- Başlık metinleri ---
        var baslikEtiketi = new Label { Text = baslik, AutoSize = true, Margin = new Padding(0), BackColor = Color.Transparent };
        _altBaslik = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(alanlarGenisligi - (markali ? 0 : 60), 0),
            Margin = new Padding(0, 6, 0, 0),
            Visible = false,
            BackColor = Color.Transparent
        };

        // --- Alanlar ---
        _alanTablosu = new TableLayoutPanel { AutoSize = true, ColumnCount = sutunSayisi, Margin = new Padding(0) };
        for (int i = 0; i < sutunSayisi; i++)
            _alanTablosu.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, AlanGenisligi + (i < sutunSayisi - 1 ? 16 : 0)));

        // --- Düğmeler ---
        TamamDugmesi = Tema.YeniDugme(tamamMetni, DugmeTuru.Birincil);
        IptalDugmesi = Tema.YeniDugme("İptal", DugmeTuru.Ikincil);
        IptalDugmesi.DialogResult = DialogResult.Cancel;
        TamamDugmesi.Margin = new Padding(8, 0, 0, 0);
        TamamDugmesi.Click += (_, _) => TamamTiklandi();

        _dugmeAlani = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            Dock = DockStyle.Fill,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0)
        };
        _dugmeAlani.Controls.Add(TamamDugmesi);
        _dugmeAlani.Controls.Add(IptalDugmesi);

        if (markali)
            MarkaliDuzen(baslikEtiketi);
        else
            BantliDuzen(baslikEtiketi, simge ?? Tema.Simgeler.Belge, simgeRengi);

        AcceptButton = TamamDugmesi;
        CancelButton = IptalDugmesi;
    }

    /// <summary>
    /// Standart pencere: üstte lacivert başlık bandı (simge, başlık, açıklama, kapat),
    /// ortada beyaz alanlar, altta açık gri düğme şeridi.
    /// </summary>
    private void BantliDuzen(Label baslikEtiketi, string simge, Color? simgeRengi)
    {
        baslikEtiketi.Font = new Font(Tema.YaziAilesi + " Semibold", 15F);
        baslikEtiketi.ForeColor = Color.White;
        _altBaslik.ForeColor = Tema.YanMenuYazi;

        var simgeKutusu = new SimgeKutusu(simge, renk: simgeRengi) { Margin = new Padding(0, 2, 16, 0) };
        var metinler = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = new Padding(0), BackColor = Color.Transparent };
        metinler.Controls.Add(baslikEtiketi);
        metinler.Controls.Add(_altBaslik);

        var bant = new TableLayoutPanel { AutoSize = true, ColumnCount = 3, Dock = DockStyle.Fill, BackColor = Tema.YanMenu, Padding = new Padding(24, 20, 12, 20), Margin = new Padding(0) };
        bant.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        bant.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bant.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        bant.Controls.Add(simgeKutusu, 0, 0);
        bant.Controls.Add(metinler, 1, 0);
        bant.Controls.Add(KapatDugmesi(Tema.YanMenuYazi, Tema.YanMenuUzeri), 2, 0);
        SurukleyiciYap(bant);
        SurukleyiciYap(metinler);
        SurukleyiciYap(baslikEtiketi);
        SurukleyiciYap(_altBaslik);

        var govde = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, Dock = DockStyle.Fill, BackColor = Tema.Kart, Padding = new Padding(28, 24, 28, 8), Margin = new Padding(0) };
        govde.Controls.Add(_alanTablosu);

        var alt = new Panel { AutoSize = true, Dock = DockStyle.Fill, BackColor = Color.FromArgb(248, 250, 252), Padding = new Padding(28, 14, 28, 14), Margin = new Padding(0) };
        alt.Paint += (_, e) => { using var k = new Pen(Tema.Kenar); e.Graphics.DrawLine(k, 0, 0, alt.Width, 0); };
        alt.Controls.Add(_dugmeAlani);

        var kok = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, Margin = new Padding(0), Padding = new Padding(0), BackColor = Tema.Kart };
        kok.Controls.Add(bant);
        kok.Controls.Add(govde);
        kok.Controls.Add(alt);
        Controls.Add(kok);
    }

    /// <summary>Giriş ekranları: solda mavi marka paneli, sağda beyaz içerik ve sağ üstte kapat.</summary>
    private void MarkaliDuzen(Label baslikEtiketi)
    {
        baslikEtiketi.Font = Tema.Baslik;
        baslikEtiketi.ForeColor = Tema.Yazi;
        _altBaslik.ForeColor = Tema.SolukYazi;
        _alanTablosu.Margin = new Padding(0, 20, 0, 0);
        _dugmeAlani.Margin = new Padding(0, 24, 0, 0);

        var ust = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Dock = DockStyle.Fill, Margin = new Padding(0), BackColor = Tema.Kart };
        ust.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ust.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        ust.Controls.Add(baslikEtiketi, 0, 0);
        Label kapat = KapatDugmesi(Tema.SolukYazi, Tema.Arkaplan);
        kapat.Margin = new Padding(0, 0, -20, 0);
        ust.Controls.Add(kapat, 1, 0);
        SurukleyiciYap(ust);

        var icerik = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, Padding = new Padding(32, 20, 32, 24), BackColor = Tema.Kart, Margin = new Padding(0) };
        icerik.Controls.Add(ust);
        icerik.Controls.Add(_altBaslik);
        icerik.Controls.Add(_alanTablosu);
        icerik.Controls.Add(_dugmeAlani);

        var dis = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Margin = new Padding(0), Padding = new Padding(0), BackColor = Tema.Kart };
        dis.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 300));
        Panel marka = MarkaPaneli();
        SurukleyiciYap(marka);
        dis.Controls.Add(marka);
        dis.Controls.Add(icerik);
        Controls.Add(dis);
    }

    /// <summary>Sağ üstteki kapatma düğmesi (İptal ile aynı işi yapar).</summary>
    private Label KapatDugmesi(Color renk, Color uzerindeRenk)
    {
        var kapat = new Label
        {
            Text = Tema.Simgeler.Kapat,
            Font = Tema.Simge(10F),
            ForeColor = renk,
            Size = new Size(36, 32),
            TextAlign = ContentAlignment.MiddleCenter,
            Cursor = Cursors.Hand,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Margin = new Padding(0)
        };
        Color normal = Color.Transparent;
        kapat.MouseEnter += (_, _) => kapat.BackColor = uzerindeRenk;
        kapat.MouseLeave += (_, _) => kapat.BackColor = normal;
        kapat.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        return kapat;
    }

    // --- Çerçevesiz pencereyi sürükleme ve gölge ---

    /// <summary>Windows işlevi: farenin tuttuğu pencereyi bırakır (pencereyi sürüklemek için).</summary>
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    /// <summary>Windows işlevi: pencereye mesaj gönderir (pencereyi sürüklemek için).</summary>
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    /// <summary>Kontrolün üzerinden basılı tutup çekince pencere taşınır (başlık çubuğu gibi).</summary>
    private void SurukleyiciYap(Control kontrol)
    {
        kontrol.MouseDown += (_, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            ReleaseCapture();
            SendMessage(Handle, 0xA1 /* WM_NCLBUTTONDOWN */, (IntPtr)2 /* HTCAPTION */, IntPtr.Zero);
        };
    }

    /// <summary>Çerçevesiz pencerenin altına Windows gölgesi.</summary>
    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams p = base.CreateParams;
            p.ClassStyle |= 0x20000;   // CS_DROPSHADOW
            return p;
        }
    }

    private readonly FlowLayoutPanel _dugmeAlani;
    private FlowLayoutPanel? _baglantilar;

    /// <summary>Alanların altına mavi bağlantı ekler (ör. "Şifremi unuttum").</summary>
    protected void BaglantiEkle(string metin, Action tiklaninca)
    {
        if (_baglantilar is null)
        {
            _baglantilar = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 2, 0, 0) };
            _alanTablosu.Controls.Add(_baglantilar);
            _alanTablosu.SetColumnSpan(_baglantilar, _sutunSayisi);
            if (_konum % _sutunSayisi != 0) _konum += _sutunSayisi - _konum % _sutunSayisi;
            _konum += _sutunSayisi;
        }

        var baglanti = new LinkLabel
        {
            Text = metin,
            AutoSize = true,
            LinkColor = Tema.Birincil,
            ActiveLinkColor = Tema.BirincilKoyu,
            LinkBehavior = LinkBehavior.HoverUnderline,
            Margin = new Padding(0, 0, 20, 0)
        };
        baglanti.LinkClicked += (_, _) => tiklaninca();
        _baglantilar.Controls.Add(baglanti);
    }

    /// <summary>Kaydet/İptal'in soluna ek bir düğme koyar (formu kapatmaz).</summary>
    protected Button EkDugmeEkle(string metin, Action tiklaninca, DugmeTuru tur = DugmeTuru.Ikincil)
    {
        Button dugme = Tema.YeniDugme(metin, tur);
        dugme.Margin = new Padding(0, 0, 8, 0);
        dugme.Click += (_, _) =>
        {
            try { tiklaninca(); }
            catch (Exception ex) { Mesaj.Hata(ex); }
        };
        _dugmeAlani.Controls.Add(dugme);
        return dugme;
    }

    /// <summary>
    /// Bilgi penceresi satırı: solda soluk etiket, sağda kalın değer (ör. "Eğitmen   Ahmet YILMAZ").
    /// İsteğe bağlı renk, değeri rozet gibi renklendirir (ör. ders durumu).
    /// </summary>
    protected void BilgiSatiriEkle(string etiket, string deger, Color? renk = null)
    {
        int genislik = AlanGenisligi * _sutunSayisi + 16 * (_sutunSayisi - 1);
        var satir = new Panel { Width = genislik, Height = 36, Margin = new Padding(0) };
        satir.Paint += (_, e) => { using var k = new Pen(Tema.Arkaplan); e.Graphics.DrawLine(k, 0, satir.Height - 1, satir.Width, satir.Height - 1); };
        satir.Controls.Add(new Label { Text = etiket, ForeColor = Tema.SolukYazi, Font = Tema.Kucuk, AutoSize = false, Size = new Size(130, 36), TextAlign = ContentAlignment.MiddleLeft });
        var degerEtiketi = new Label
        {
            Text = deger,
            Font = Tema.GovdeKalin,
            ForeColor = renk ?? Tema.Yazi,
            AutoSize = renk is not null,
            Size = new Size(genislik - 130, 36),
            TextAlign = ContentAlignment.MiddleLeft,
            Location = new Point(130, renk is null ? 0 : 7),
            AutoEllipsis = true
        };
        if (renk is Color r)
        {
            degerEtiketi.BackColor = Tema.AcikTon(r);
            degerEtiketi.Padding = new Padding(8, 2, 8, 2);
            degerEtiketi.Font = Tema.KucukKalin;
        }
        satir.Controls.Add(degerEtiketi);

        if (_konum % _sutunSayisi != 0) _konum += _sutunSayisi - _konum % _sutunSayisi;
        _alanTablosu.Controls.Add(satir);
        _alanTablosu.SetColumnSpan(satir, _sutunSayisi);
        _konum += _sutunSayisi;
    }

    /// <summary>Başlığın altında görünen açıklama.</summary>
    protected void AltBaslikYaz(string metin)
    {
        _altBaslik.Text = metin;
        _altBaslik.Visible = true;
    }

    /// <summary>Alanların arasına tüm genişliği kaplayan bilgi metni ekler; metni sonradan değiştirmek için etiketi döner.</summary>
    protected Label AciklamaEkle(string metin)
    {
        var etiket = new Label
        {
            Text = metin,
            AutoSize = true,
            ForeColor = Tema.SolukYazi,
            BackColor = Tema.Arkaplan,
            Padding = new Padding(10, 8, 10, 8),
            MinimumSize = new Size(AlanGenisligi * _sutunSayisi + 16 * (_sutunSayisi - 1), 0),
            MaximumSize = new Size(AlanGenisligi * _sutunSayisi + 16 * (_sutunSayisi - 1), 0),
            Margin = new Padding(0, 4, 0, 12)
        };
        _alanTablosu.Controls.Add(etiket);
        _alanTablosu.SetColumnSpan(etiket, _sutunSayisi);

        // Açıklama yeni bir satırda başlar ve tüm satırı kaplar
        if (_konum % _sutunSayisi != 0) _konum += _sutunSayisi - _konum % _sutunSayisi;
        _konum += _sutunSayisi;
        return etiket;
    }

    /// <summary>Bir alanı (etiketi ve kutusuyla birlikte) gösterir veya gizler; form boyutu kendiliğinden ayarlanır.</summary>
    protected void AlaniGoster(Control kontrol, bool gorunur)
    {
        Control? hucre = kontrol;
        while (hucre is not null && hucre.Parent != _alanTablosu)
            hucre = hucre.Parent;
        if (hucre is null)
            return;

        // Form henüz gösterilmemişse Visible her zaman false döndüğü için mevcut değerle karşılaştırma yapılmaz
        hucre.Visible = gorunur;
        if (gorunur)
        {
            // Gizliyken boyutlanamayan iç kontroller (açılır liste vb.) yeniden yerleştirilir ve çizilir
            foreach (Control c in TumAltKontroller(hucre))
                c.PerformLayout();
            hucre.Invalidate(true);
        }
    }

    /// <summary>Bir kontrolün içindeki bütün kontrolleri, iç içe olanlar dahil sırayla verir.</summary>
    private static IEnumerable<Control> TumAltKontroller(Control kok)
    {
        foreach (Control c in kok.Controls)
        {
            yield return c;
            foreach (Control alt in TumAltKontroller(c))
                yield return alt;
        }
    }

    /// <param name="yukseklik">Kutunun yüksekliği (çok satırlı not alanları için daha büyük verilir).</param>
    /// <param name="tumSatir">Çok sütunlu formda alanın tüm satırı kaplayıp kaplamayacağı.</param>
    protected T AlanEkle<T>(string etiket, T kontrol, int yukseklik = 38, bool tumSatir = false) where T : Control
    {
        string ad = etiket.TrimEnd(':', ' ');
        int genislik = tumSatir ? AlanGenisligi * _sutunSayisi + 16 * (_sutunSayisi - 1) : AlanGenisligi;

        // Tüm satırı kaplayan alan yeni satırda başlar
        if (tumSatir && _konum % _sutunSayisi != 0) _konum += _sutunSayisi - _konum % _sutunSayisi;

        // Sütunlar arası 16 piksellik boşluk sütun genişliğinde tanımlıdır (hücrede değil); böylece
        // bir alan gizlenip diğerleri başka sütuna kaysa da hiçbir kutu daralmaz
        var hucre = new Panel { Width = genislik, Height = yukseklik + 30, Margin = new Padding(0, tumSatir ? 12 : 0, 0, 6) };
        _konum += tumSatir ? _sutunSayisi : 1;

        var etiketKontrolu = new Label { Text = ad, Font = Tema.KucukKalin, ForeColor = Tema.SolukYazi, AutoSize = true, Location = new Point(0, 0) };

        kontrol.Font = Tema.Govde;
        Control gorunen = kontrol is CheckBox or YildizPuani ? kontrol : new KutuCercevesi(kontrol);
        gorunen.Location = new Point(0, 24);
        gorunen.Width = genislik;
        if (gorunen is KutuCercevesi) gorunen.Height = yukseklik;
        if (tumSatir)
        {
            _alanTablosu.Controls.Add(hucre);
            _alanTablosu.SetColumnSpan(hucre, _sutunSayisi);
            hucre.Controls.Add(etiketKontrolu);
            hucre.Controls.Add(gorunen);
            _alanlar[ad] = kontrol;
            return kontrol;
        }

        hucre.Controls.Add(etiketKontrolu);
        hucre.Controls.Add(gorunen);
        _alanTablosu.Controls.Add(hucre);

        _alanlar[ad] = kontrol;
        return kontrol;
    }

    /// <summary>Görüntüleme modu: kutular kilitlenir, yalnızca "Kapat" düğmesi kalır.</summary>
    protected void SaltOkunurYap()
    {
        foreach (Control kontrol in _alanlar.Values)
        {
            if (kontrol is TextBox t)
                t.ReadOnly = true;
            else
                kontrol.Enabled = false;
            (kontrol.Parent as KutuCercevesi ?? kontrol.Parent?.Parent as KutuCercevesi)?.Kilitle();
        }
        TamamDugmesi.Visible = false;
        IptalDugmesi.Text = "Kapat";
    }

    protected static TextBox SifreKutusu() => new() { UseSystemPasswordChar = true };

    protected static DateTimePicker TarihSecici() => new() { Format = DateTimePickerFormat.Short };

    protected static ComboBox SecimKutusu() => new() { DropDownStyle = ComboBoxStyle.DropDownList };

    protected static NumericUpDown SayiKutusu(decimal en, decimal enCok, int ondalik = 0) => new()
    {
        Minimum = en,
        Maximum = enCok,
        DecimalPlaces = ondalik,
        ThousandsSeparator = true,
        TextAlign = HorizontalAlignment.Right
    };

    /// <summary>ComboBox'ta değeri verilen seçeneği seçer.</summary>
    protected static void SecimYap<T>(ComboBox kutu, T deger)
    {
        foreach (object oge in kutu.Items)
            if (oge is Metinler.Secenek<T> s && EqualityComparer<T>.Default.Equals(s.Deger, deger))
            {
                kutu.SelectedItem = oge;
                return;
            }
    }

    /// <summary>ComboBox'ta seçili seçeneğin değeri; seçim yoksa anlaşılır bir hata verir.</summary>
    protected static T SeciliDeger<T>(ComboBox kutu, string alanAdi) =>
        kutu.SelectedItem is Metinler.Secenek<T> s
            ? s.Deger
            : throw new DogrulamaException(alanAdi, $"Lütfen {alanAdi.ToLower()} seçin.");

    /// <summary>Alt sınıfın asıl işi: servisi çağırır. Hata fırlatırsa form açık kalır.</summary>
    protected abstract void Kaydet();

    /// <summary>Kaydet'e basılınca alt sınıfın Kaydet metodu çalışır; hata olursa mesaj gösterilir ve pencere açık kalır.</summary>
    private void TamamTiklandi()
    {
        try
        {
            Cursor = Cursors.WaitCursor;
            Kaydet();
            DialogResult = DialogResult.OK;   // başarılıysa form kapanır
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);

            // Hatalı alan biliniyorsa (ör. "Telefon") imleç o kutuya gider
            if (ex is DogrulamaException dogrulama && _alanlar.TryGetValue(dogrulama.AlanAdi, out Control? alan))
                alan.Focus();
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    /// <summary>Giriş ekranlarının solundaki logo ve tanıtım paneli.</summary>
    private static Panel MarkaPaneli()
    {
        var panel = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Birincil, Margin = new Padding(0), Padding = new Padding(32) };

        var simge = Cizim.SimgeEtiketi(Tema.Simgeler.Araba, 30F, Color.White);
        simge.Location = new Point(32, 40);
        var ad = new Label { Text = "KursPilot", Font = new Font(Tema.YaziAilesi + " Semibold", 24F), ForeColor = Color.White, AutoSize = true, Location = new Point(28, 92) };
        var slogan = new Label
        {
            Text = "Yapay zekâ destekli\nsürücü kursu yönetim sistemi",
            ForeColor = Tema.BirincilAcik,
            AutoSize = true,
            Location = new Point(32, 140)
        };
        panel.Controls.AddRange(new Control[] { simge, ad, slogan });

        // Özellik listesi: her satırda onay simgesi ve metin
        string[] ozellikler = { "Kursiyer ve ders takibi", "Sınav ve ödeme yönetimi", "Yapay zekâ Trafik Asistanı" };
        for (int i = 0; i < ozellikler.Length; i++)
        {
            int y = 222 + i * 38;
            var onay = Cizim.SimgeEtiketi(Tema.Simgeler.Onay, 10F, Color.White);
            onay.Location = new Point(32, y + 2);
            panel.Controls.Add(onay);
            panel.Controls.Add(new Label { Text = ozellikler[i], ForeColor = Color.White, AutoSize = true, Location = new Point(56, y) });
        }
        return panel;
    }
}
