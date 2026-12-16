using SurucuKursu.Business;
using SurucuKursu.Business.Common;
using SurucuKursu.Business.YapayZeka;
using SurucuKursu.Entities.Entities;
using SurucuKursu.Entities.Enums;
using SurucuKursu.UI.Ortak;

namespace SurucuKursu.UI.Ekranlar;

/// <summary>
/// Kursiyer Değerlendirme ekranı: soldan bir kursiyer seçilir, sağda eğitim özeti ve yapay zekânın
/// hazırladığı gelişim raporu gösterilir. Eğitmen yalnızca ders verdiği kursiyerleri görür.
/// Modele kişisel veri gönderilmez; gönderilen anonim veri ekranda ayrıca gösterilebilir.
/// </summary>
public class KursiyerDegerlendirmeSayfasi : UserControl
{
    /// <summary>Listedeki bir kursiyer satırı.</summary>
    private sealed record KursiyerSatiri(int Id, string Kursiyer, string Sinif, int Ders);

    private const string DegerlendirMetni = "Yapay Zekâ ile Değerlendir";

    private readonly Oturum _oturum;
    private readonly KursiyerDegerlendirici _degerlendirici;
    private readonly Dictionary<int, string> _raporlar = new();   // bu oturumda hazırlanan raporlar

    private readonly TextBox _arama;
    private readonly DataGridView _liste;
    private readonly AvatarDaire _avatar;
    private readonly Label _ad;
    private readonly Label _ozet;
    private readonly Button _degerlendir;
    private readonly LinkLabel _veriBaglantisi;
    private readonly RichTextBox _rapor;
    private readonly Label[] _istatistikler = new Label[4];

    private Kursiyer? _secili;
    private int? _hazirlananId;          // raporu hazırlanmakta olan kursiyer
    private bool _veriGosteriliyor;      // rapor yerine modele gönderilen veri mi gösteriliyor

    /// <summary>Sayfa, yetki kontrolüyle oluşturulan değerlendirici ile açılır.</summary>
    public KursiyerDegerlendirmeSayfasi(Oturum oturum)
        : this(oturum, YapayZekaFabrikasi.KursiyerDegerlendiriciOlustur(oturum))
    {
    }

    /// <summary>Değerlendirici dışarıdan verilerek de oluşturulabilir (denemelerde sahte yapay zekâ servisiyle kullanılır).</summary>
    public KursiyerDegerlendirmeSayfasi(Oturum oturum, KursiyerDegerlendirici degerlendirici)
    {
        _oturum = oturum;
        _degerlendirici = degerlendirici;
        BackColor = Tema.Arkaplan;

        _arama = new TextBox { PlaceholderText = "Kursiyer ara..." };
        _arama.TextChanged += (_, _) => ListeyiYenile();
        _liste = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToResizeRows = false,
            RowHeadersVisible = false,
            MultiSelect = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        Tema.Tablo(_liste);
        _liste.SelectionChanged += (_, _) => SecimDegisti();

        _avatar = new AvatarDaire("", 48) { Location = new Point(0, 4) };
        _ad = new Label { Font = Tema.AltBaslik, ForeColor = Tema.Yazi, AutoSize = true, Location = new Point(62, 4), BackColor = Tema.Kart };
        _ozet = new Label { Font = Tema.Kucuk, ForeColor = Tema.SolukYazi, AutoSize = true, Location = new Point(63, 30), BackColor = Tema.Kart };
        _degerlendir = Tema.YeniDugme(DegerlendirMetni, DugmeTuru.Birincil);
        _degerlendir.Click += (_, _) => Degerlendir();
        _veriBaglantisi = new LinkLabel { AutoSize = true, Font = Tema.Kucuk, LinkColor = Tema.Birincil, ActiveLinkColor = Tema.BirincilKoyu, BackColor = Tema.Kart };
        _veriBaglantisi.LinkClicked += (_, _) => VeriGosteriminiDegistir();
        _rapor = new RichTextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            BackColor = RaporZemini,
            Font = Tema.Govde,
            DetectUrls = false
        };

        Controls.Add(DetayKarti());
        Controls.Add(new Panel { Dock = DockStyle.Left, Width = 20 });
        Controls.Add(ListeKarti());

        ListeyiYenile();
    }

    private static readonly Color RaporZemini = Color.FromArgb(248, 250, 252);

    // ---------- Yerleşim ----------

    /// <summary>Sol kart: arama kutusu ve kursiyer listesi.</summary>
    private KartPanel ListeKarti()
    {
        var kart = new KartPanel { Dock = DockStyle.Left, Width = 320, Padding = new Padding(16) };
        var baslik = new Label { Text = "Kursiyerler", Font = Tema.AltBaslik, ForeColor = Tema.Yazi, Dock = DockStyle.Top, Height = 34, BackColor = Tema.Kart };
        var arama = new KutuCercevesi(_arama) { Dock = DockStyle.Top };
        var bosluk = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Tema.Kart };

        kart.Controls.Add(_liste);
        kart.Controls.Add(bosluk);
        kart.Controls.Add(arama);
        kart.Controls.Add(baslik);
        return kart;
    }

    /// <summary>Sağ kart: kursiyer başlığı, eğitim özeti kutuları ve rapor alanı.</summary>
    private KartPanel DetayKarti()
    {
        var kart = new KartPanel { Dock = DockStyle.Fill, Padding = new Padding(24, 20, 24, 20) };

        var ust = new Panel { Dock = DockStyle.Top, Height = 66, BackColor = Tema.Kart };
        ust.Controls.AddRange(new Control[] { _avatar, _ad, _ozet, _degerlendir });
        ust.Resize += (_, _) => _degerlendir.Location = new Point(ust.Width - _degerlendir.Width, 8);

        var raporBasligi = new Panel { Dock = DockStyle.Top, Height = 40, BackColor = Tema.Kart };
        raporBasligi.Controls.Add(new Label { Text = "Yapay zekâ gelişim raporu", Font = Tema.GovdeKalin, ForeColor = Tema.Yazi, AutoSize = true, Location = new Point(0, 12), BackColor = Tema.Kart });
        raporBasligi.Controls.Add(_veriBaglantisi);
        raporBasligi.Resize += (_, _) => _veriBaglantisi.Location = new Point(raporBasligi.Width - _veriBaglantisi.Width, 14);

        var raporKutusu = new KartPanel { Dock = DockStyle.Fill, BackColor = RaporZemini, Padding = new Padding(18, 14, 8, 14) };
        raporKutusu.Controls.Add(_rapor);

        kart.Controls.Add(raporKutusu);
        kart.Controls.Add(raporBasligi);
        kart.Controls.Add(IstatistikSatiri());
        kart.Controls.Add(ust);
        return kart;
    }

    /// <summary>Eğitim özetini gösteren, eşit genişlikte dört küçük kutu.</summary>
    private TableLayoutPanel IstatistikSatiri()
    {
        string[] basliklar = { "Direksiyon eğitimi", "Ortalama performans", "Teorik sınav", "Direksiyon sınavı" };
        var satir = new TableLayoutPanel { Dock = DockStyle.Top, Height = 86, ColumnCount = basliklar.Length, RowCount = 1, BackColor = Tema.Kart, Padding = new Padding(0, 8, 0, 8) };
        satir.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        for (int i = 0; i < basliklar.Length; i++)
        {
            satir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / basliklar.Length));
            var kutu = new KartPanel { Dock = DockStyle.Fill, BackColor = RaporZemini, Padding = new Padding(0), Margin = new Padding(0, 0, i < basliklar.Length - 1 ? 12 : 0, 0) };
            kutu.Controls.Add(new Label { Text = basliklar[i], Font = Tema.Kucuk, ForeColor = Tema.SolukYazi, AutoSize = true, Location = new Point(14, 9), BackColor = RaporZemini });
            _istatistikler[i] = new Label
            {
                Font = Tema.GovdeKalin,
                ForeColor = Tema.Yazi,
                AutoEllipsis = true,
                Bounds = new Rectangle(14, 32, kutu.Width - 24, 22),
                Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top,
                BackColor = RaporZemini
            };
            kutu.Controls.Add(_istatistikler[i]);
            satir.Controls.Add(kutu, i, 0);
        }
        return satir;
    }

    // ---------- Liste ve seçim ----------

    /// <summary>Kursiyerleri arama metnine göre listeler. Eğitmen yalnızca ders verdiği kursiyerleri görür.</summary>
    private void ListeyiYenile()
    {
        try
        {
            using var servisler = new Servisler(_oturum);
            List<KursiyerSatiri> satirlar = servisler.Kursiyer.Ara(_arama.Text)
                .Where(k => _oturum.Rol != KullaniciRolu.Egitmen || k.Dersler.Any(d => d.EgitmenId == _oturum.EgitmenId))
                .Select(k => new KursiyerSatiri(k.Id, k.AdSoyad, k.EhliyetSinifi?.Kod ?? "",
                                                k.Dersler.Count(d => d.Durum == DersDurumu.Tamamlandi)))
                .ToList();

            _liste.DataSource = satirlar;
            _liste.Columns[nameof(KursiyerSatiri.Id)]!.Visible = false;
            _liste.Columns[nameof(KursiyerSatiri.Sinif)]!.HeaderText = "Sınıf";
            _liste.Columns[nameof(KursiyerSatiri.Sinif)]!.FillWeight = 40;
            _liste.Columns[nameof(KursiyerSatiri.Ders)]!.FillWeight = 40;
            SecimDegisti();
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }

    /// <summary>Listede seçilen kursiyerin ayrıntıları yüklenir ve gösterilir.</summary>
    private void SecimDegisti()
    {
        // SelectionChanged sırasında CurrentRow henüz eski satırı gösterebilir; seçili satırlar ise günceldir
        if (_liste.SelectedRows.Count == 0 || _liste.SelectedRows[0].DataBoundItem is not KursiyerSatiri satir)
        {
            KursiyeriGoster(null);
            return;
        }
        if (_secili?.Id == satir.Id)
            return;

        try
        {
            using var servisler = new Servisler(_oturum);
            KursiyeriGoster(servisler.Kursiyer.DetayliGetir(satir.Id));
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }

    // ---------- Kursiyer bilgileri ----------

    /// <summary>Seçili kursiyerin adı, özeti ve dört özet kutusu doldurulur.</summary>
    private void KursiyeriGoster(Kursiyer? kursiyer)
    {
        _secili = kursiyer;
        _veriGosteriliyor = false;

        _avatar.Text = kursiyer is null ? "" : Tema.BasHarfler(kursiyer.AdSoyad);
        _avatar.Invalidate();
        _ad.Text = kursiyer?.AdSoyad ?? "Kursiyer seçilmedi";
        _ozet.Text = kursiyer is null ? "Soldaki listeden bir kursiyer seçin." : OzetMetni(kursiyer);

        string[] degerler = kursiyer is null
            ? new[] { "-", "-", "-", "-" }
            : new[]
            {
                $"{kursiyer.TamamlananDireksiyonSaati:0.#} / {kursiyer.EhliyetSinifi?.GerekliDireksiyonSaati} saat",
                OrtalamaPerformans(kursiyer),
                SinavSonucu<TeorikSinav>(kursiyer),
                SinavSonucu<DireksiyonSinavi>(kursiyer)
            };
        for (int i = 0; i < degerler.Length; i++)
            _istatistikler[i].Text = degerler[i];

        DurumuGuncelle();
    }

    /// <summary>Başlığın altındaki satır: sınıf, durum, yaş ve dersleri veren eğitmenler.</summary>
    private static string OzetMetni(Kursiyer kursiyer)
    {
        IEnumerable<string> egitmenler = kursiyer.Dersler.Where(d => d.Egitmen is not null)
                                                         .Select(d => d.Egitmen!.AdSoyad).Distinct();
        string egitmenMetni = egitmenler.Any() ? string.Join(", ", egitmenler) : "henüz ders yok";
        return $"{kursiyer.EhliyetSinifi?.Kod} sınıfı   ·   {Metinler.Durum(kursiyer.Durum)}   ·   {kursiyer.Yas} yaş   ·   Eğitmenler: {egitmenMetni}";
    }

    /// <summary>Tamamlanan derslerin puan ortalamasını hesaplar.</summary>
    private static string OrtalamaPerformans(Kursiyer kursiyer)
    {
        List<int> puanlar = kursiyer.Dersler.Where(d => d.Durum == DersDurumu.Tamamlandi && d.Performans is not null)
                                            .Select(d => d.Performans!.Value).ToList();
        return puanlar.Count == 0 ? "Puan yok" : $"{puanlar.Average():0.0} / 5   ({puanlar.Count} ders)";
    }

    /// <summary>Belirli türdeki sınavın durumu: Geçti, Kaldı (deneme sayısıyla) veya Girmedi.</summary>
    private static string SinavSonucu<TSinav>(Kursiyer kursiyer) where TSinav : Sinav
    {
        List<TSinav> sinavlar = kursiyer.Sinavlar.OfType<TSinav>().ToList();
        if (sinavlar.Count == 0)
            return "Girmedi";
        return sinavlar.Any(s => s.BasariliMi()) ? "Geçti" : $"Kaldı ({sinavlar.Count} deneme)";
    }

    // ---------- Rapor ----------

    private bool TamamlanmisDersiVar => _secili?.Dersler.Any(d => d.Durum == DersDurumu.Tamamlandi) == true;

    /// <summary>Düğmeyi ve rapor alanını seçili kursiyerin durumuna göre günceller.</summary>
    private void DurumuGuncelle()
    {
        bool raporVar = _secili is not null && _raporlar.ContainsKey(_secili.Id);
        _degerlendir.Enabled = TamamlanmisDersiVar && _hazirlananId is null;
        _degerlendir.Text = _hazirlananId is not null ? "Değerlendiriliyor..." : raporVar ? "Yeniden Değerlendir" : DegerlendirMetni;
        _degerlendir.Left = _degerlendir.Parent!.Width - _degerlendir.Width;

        _veriBaglantisi.Visible = _secili is not null;
        _veriBaglantisi.Text = _veriGosteriliyor ? "Raporu göster" : "Modele gönderilen veriyi göster";
        _veriBaglantisi.Left = _veriBaglantisi.Parent!.Width - _veriBaglantisi.Width;

        if (_secili is null)
            DuzYaz("Değerlendirmek için soldaki listeden bir kursiyer seçin.", Tema.SolukYazi);
        else if (_veriGosteriliyor)
            DuzYaz("Yapay zekâya yalnızca aşağıdaki anonim veriler gönderilir; ad, T.C. Kimlik No ve telefon gönderilmez.\n\n" +
                   KursiyerDegerlendirici.VeriOzetiOlustur(_secili), Tema.Yazi);
        else if (_hazirlananId == _secili.Id)
            DuzYaz("Rapor hazırlanıyor, lütfen bekleyin...", Tema.SolukYazi);
        else if (_raporlar.TryGetValue(_secili.Id, out string? rapor))
            RaporuYaz(rapor);
        else if (!TamamlanmisDersiVar)
            DuzYaz("Bu kursiyerin henüz tamamlanmış dersi yok. Değerlendirme için en az bir tamamlanmış ders gerekir.", Tema.SolukYazi);
        else
            DuzYaz("Bu kursiyer için henüz rapor hazırlanmadı.\n\n" +
                   $"\"{DegerlendirMetni}\" düğmesi kursiyerin ders performanslarını, eğitmen notlarını ve sınav sonuçlarını " +
                   "yapay zekâya gönderir ve eğitmen için bir gelişim raporu hazırlar. Modele kişisel bilgiler gönderilmez; " +
                   "gönderilen veri sağ üstteki bağlantıdan görülebilir.", Tema.SolukYazi);
    }

    /// <summary>Rapor yapay zekâdan arka planda istenir; beklerken düğme kapalı kalır, gelen rapor saklanır.</summary>
    private async void Degerlendir()
    {
        if (_secili is null)
            return;

        Kursiyer kursiyer = _secili;
        _hazirlananId = kursiyer.Id;
        _veriGosteriliyor = false;
        DurumuGuncelle();

        try
        {
            string rapor = await _degerlendirici.DegerlendirAsync(kursiyer);
            if (IsDisposed)
                return;   // rapor beklenirken oturum kapatıldıysa
            _raporlar[kursiyer.Id] = rapor;
        }
        catch (Exception ex)
        {
            if (IsDisposed)
                return;
            Mesaj.Hata(ex);
        }

        _hazirlananId = null;
        DurumuGuncelle();
    }

    /// <summary>Rapor ile modele gönderilen anonim veri arasında geçiş yapar.</summary>
    private void VeriGosteriminiDegistir()
    {
        _veriGosteriliyor = !_veriGosteriliyor;
        DurumuGuncelle();
    }

    /// <summary>Rapor alanına tek renkte düz metin yazar.</summary>
    private void DuzYaz(string metin, Color renk)
    {
        _rapor.Clear();
        _rapor.SelectionFont = Tema.Govde;
        _rapor.SelectionColor = renk;
        _rapor.AppendText(metin);
        BasaKaydir();
    }

    /// <summary>Raporu yazar: "**" işaretleri arasındaki metin kalın, diğerleri normal yazılır.</summary>
    private void RaporuYaz(string rapor)
    {
        _rapor.Clear();
        foreach (string satir in Metinler.YanitSatirlari(rapor.Trim()))
        {
            string[] parcalar = satir.Split("**");
            for (int i = 0; i < parcalar.Length; i++)
                Ekle(parcalar[i], kalin: i % 2 == 1);
            Ekle("\n", kalin: false);
        }
        BasaKaydir();
    }

    /// <summary>Metin eklendikçe kutu sona kayar; yazma bitince metnin başı gösterilir.</summary>
    private void BasaKaydir()
    {
        _rapor.SelectionStart = 0;
        _rapor.ScrollToCaret();
    }

    /// <summary>Rapor alanının sonuna kalın veya normal yazıyla metin ekler.</summary>
    private void Ekle(string metin, bool kalin)
    {
        _rapor.SelectionStart = _rapor.TextLength;
        _rapor.SelectionFont = kalin ? Tema.GovdeKalin : Tema.Govde;
        _rapor.SelectionColor = Tema.Yazi;
        _rapor.SelectedText = metin;
    }
}
