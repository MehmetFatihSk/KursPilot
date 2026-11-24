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

    /// <summary>Etiket adı → kutu. Doğrulama hatasında ilgili kutuya odaklanmak için.</summary>
    private readonly Dictionary<string, Control> _alanlar = new();

    protected readonly Button TamamDugmesi;
    protected readonly Button IptalDugmesi;
    private readonly Label _altBaslik;

    protected DiyalogFormu(string baslik, string tamamMetni = "Kaydet", int sutunSayisi = 1, bool markali = false)
    {
        _sutunSayisi = sutunSayisi;

        Text = baslik;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BackColor = Tema.Kart;
        Font = Tema.Govde;

        // --- Başlık ---
        var baslikEtiketi = new Label { Text = baslik, Font = Tema.Baslik, ForeColor = Tema.Yazi, AutoSize = true, Margin = new Padding(0) };
        _altBaslik = new Label
        {
            AutoSize = true,
            ForeColor = Tema.SolukYazi,
            MaximumSize = new Size(AlanGenisligi * sutunSayisi + 16 * (sutunSayisi - 1), 0),
            Margin = new Padding(0, 4, 0, 0),
            Visible = false
        };

        // --- Alanlar ---
        _alanTablosu = new TableLayoutPanel { AutoSize = true, ColumnCount = sutunSayisi, Margin = new Padding(0, 20, 0, 0) };
        for (int i = 0; i < sutunSayisi; i++)
            _alanTablosu.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, AlanGenisligi + (i < sutunSayisi - 1 ? 16 : 0)));

        // --- Düğmeler ---
        TamamDugmesi = Tema.YeniDugme(tamamMetni, DugmeTuru.Birincil);
        IptalDugmesi = Tema.YeniDugme("İptal", DugmeTuru.Ikincil);
        IptalDugmesi.DialogResult = DialogResult.Cancel;
        TamamDugmesi.Margin = new Padding(8, 0, 0, 0);
        TamamDugmesi.Click += (_, _) => TamamTiklandi();

        var dugmeler = _dugmeAlani = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 24, 0, 0),
            WrapContents = false
        };
        dugmeler.Controls.Add(TamamDugmesi);
        dugmeler.Controls.Add(IptalDugmesi);

        var icerik = new TableLayoutPanel { AutoSize = true, ColumnCount = 1, Padding = new Padding(32, 28, 32, 24), BackColor = Tema.Kart };
        icerik.Controls.Add(baslikEtiketi);
        icerik.Controls.Add(_altBaslik);
        icerik.Controls.Add(_alanTablosu);
        icerik.Controls.Add(dugmeler);

        var dis = new TableLayoutPanel { AutoSize = true, ColumnCount = markali ? 2 : 1, Margin = new Padding(0), Padding = new Padding(0) };
        if (markali)
        {
            dis.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 300));
            dis.Controls.Add(MarkaPaneli());
        }
        dis.Controls.Add(icerik);
        Controls.Add(dis);

        AcceptButton = TamamDugmesi;
        CancelButton = IptalDugmesi;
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

    /// <summary>Şu anki alt başlık metni.</summary>
    protected string AltBaslikMetni => _altBaslik.Text;

    /// <summary>Başlığın altında görünen açıklama.</summary>
    protected void AltBaslikYaz(string metin)
    {
        _altBaslik.Text = metin;
        _altBaslik.Visible = true;
    }

    /// <summary>Alanların arasına tüm genişliği kaplayan bilgi metni ekler.</summary>
    protected void AciklamaEkle(string metin)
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
    }

    /// <summary>Etiketi üstte, kutusu altta olan bir alan ekler ve kutuyu geri döner.</summary>
    protected T AlanEkle<T>(string etiket, T kontrol) where T : Control
    {
        string ad = etiket.TrimEnd(':', ' ');

        // Son sütun dışındaki hücrelerin sağında 16 piksel boşluk bırakılır
        bool sonSutun = _konum % _sutunSayisi == _sutunSayisi - 1;
        var hucre = new Panel { Width = AlanGenisligi, Height = 68, Margin = new Padding(0, 0, sonSutun ? 0 : 16, 6) };
        _konum++;

        var etiketKontrolu = new Label { Text = ad, Font = Tema.KucukKalin, ForeColor = Tema.SolukYazi, AutoSize = true, Location = new Point(0, 0) };

        kontrol.Font = Tema.Govde;
        Control gorunen = kontrol is CheckBox ? kontrol : new KutuCercevesi(kontrol);
        gorunen.Location = new Point(0, 24);
        gorunen.Width = AlanGenisligi;
        if (gorunen is KutuCercevesi) gorunen.Height = 38;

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
        var ozellikler = new Label
        {
            Text = "✓  Kursiyer ve ders takibi\n\n✓  Sınav ve ödeme yönetimi\n\n✓  Yapay zekâ Trafik Asistanı",
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(32, 220)
        };
        panel.Controls.AddRange(new Control[] { simge, ad, slogan, ozellikler });
        return panel;
    }
}
