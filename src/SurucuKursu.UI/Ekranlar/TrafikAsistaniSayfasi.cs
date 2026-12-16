using SurucuKursu.Business.Common;
using SurucuKursu.Business.YapayZeka;
using SurucuKursu.UI.Ortak;

namespace SurucuKursu.UI.Ekranlar;

/// <summary>
/// Trafik Asistanı sohbet ekranı. Kullanıcı trafik ve ehliyet konularında soru yazar, yanıt yapay zekâdan gelir.
/// Konu dışı soruların reddedilmesi, soru uzunluğu ve soru hakkı sınırları TrafikAsistani sınıfında uygulanır;
/// bu ekran yalnızca mesajları gösterir. Sohbet, oturum kapatılana kadar sayfayla birlikte korunur.
/// </summary>
public class TrafikAsistaniSayfasi : UserControl
{
    private static readonly string[] OrnekSorular =
    {
        "Dönel kavşakta geçiş önceliği kimdedir?",
        "Direksiyon sınavında en sık yapılan hatalar nelerdir?",
        "Şerit değiştirirken nelere dikkat etmeliyim?",
        "Kanaması olan bir yaralıya ilk yardım nasıl yapılır?"
    };

    private const string KarsilamaMetni =
        "Merhaba, ben KursPilot Trafik Asistanı. Trafik kuralları, trafik işaretleri, ilk yardım, araç tekniği " +
        "ve ehliyet sınavları hakkındaki sorularınızı yanıtlayabilirim.\r\n\r\n" +
        "Aşağıdaki örnek sorulardan birini seçebilir veya kendi sorunuzu yazabilirsiniz.";

    private readonly TrafikAsistani _asistan;
    private readonly FlowLayoutPanel _mesajlar;
    private readonly TextBox _soru;
    private readonly Button _gonder;
    private readonly Label _karakterSayaci;
    private readonly Label _kalanHak;
    private FlowLayoutPanel? _oneriler;

    /// <summary>Sayfa, yetki kontrolüyle oluşturulan Trafik Asistanı ile açılır.</summary>
    public TrafikAsistaniSayfasi(Oturum oturum) : this(YapayZekaFabrikasi.TrafikAsistaniOlustur(oturum))
    {
    }

    /// <summary>Asistan dışarıdan verilerek de oluşturulabilir (denemelerde sahte yapay zekâ servisiyle kullanılır).</summary>
    public TrafikAsistaniSayfasi(TrafikAsistani asistan)
    {
        _asistan = asistan;
        BackColor = Tema.Arkaplan;

        _kalanHak = new Label { AutoSize = false, Size = new Size(170, 20), TextAlign = ContentAlignment.MiddleRight, Font = Tema.KucukKalin, BackColor = Tema.Kart };
        _mesajlar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = Tema.Kart,
            Padding = new Padding(24, 20, 24, 8)
        };
        _mesajlar.SizeChanged += (_, _) => MesajlariBoyutla();

        _soru = new TextBox { Multiline = true };
        _soru.KeyDown += SoruKutusuTusBasildi;
        _soru.TextChanged += (_, _) => KarakterSayaciniGuncelle();
        _gonder = Tema.YeniDugme("Gönder", DugmeTuru.Birincil);
        _gonder.Click += (_, _) => Gonder();
        _karakterSayaci = new Label { AutoSize = true, Font = Tema.Kucuk, BackColor = Tema.Kart, Margin = new Padding(0, 6, 0, 0) };

        // Kenarlardaki boşluk, iç panellerin kartın yuvarlak köşelerini örtmemesi içindir
        var kart = new KartPanel { Dock = DockStyle.Fill, Padding = new Padding(2, 8, 2, 8) };
        kart.Controls.Add(_mesajlar);
        kart.Controls.Add(UstBolum());
        kart.Controls.Add(AltBolum());
        Controls.Add(kart);

        KarsilamayiGoster();
        HakBilgisiniGuncelle();
        KarakterSayaciniGuncelle();
    }

    // ---------- Yerleşim ----------

    /// <summary>Üst bölüm: simge, başlık, açıklama; sağda kalan soru hakkı ve "Yeni Sohbet" düğmesi.</summary>
    private Panel UstBolum()
    {
        var panel = new Panel { Dock = DockStyle.Top, Height = 76, BackColor = Tema.Kart };
        panel.Paint += (_, e) =>
        {
            using var kalem = new Pen(Tema.Kenar);
            e.Graphics.DrawLine(kalem, 0, panel.Height - 1, panel.Width, panel.Height - 1);
        };

        var simge = new SimgeKutusu(Tema.Simgeler.Sohbet) { Location = new Point(24, 14) };
        var baslik = new Label { Text = "Trafik Asistanı", Font = Tema.AltBaslik, ForeColor = Tema.Yazi, AutoSize = true, Location = new Point(80, 14), BackColor = Tema.Kart };
        var aciklama = new Label
        {
            Text = "Yalnızca trafik ve ehliyet konularındaki sorular yanıtlanır.   Sağlayıcı: " + _asistan.SaglayiciAdi,
            Font = Tema.Kucuk,
            ForeColor = Tema.SolukYazi,
            AutoSize = true,
            Location = new Point(81, 40),
            BackColor = Tema.Kart
        };

        Button yeniSohbet = Tema.YeniDugme("Yeni Sohbet", DugmeTuru.Ikincil);
        yeniSohbet.Click += (_, _) => YeniSohbet();

        panel.Controls.AddRange(new Control[] { simge, baslik, aciklama, _kalanHak, yeniSohbet });
        panel.Resize += (_, _) =>
        {
            yeniSohbet.Location = new Point(panel.Width - yeniSohbet.Width - 24, 20);
            _kalanHak.Location = new Point(yeniSohbet.Left - _kalanHak.Width - 16, 28);
        };
        return panel;
    }

    /// <summary>Alt bölüm: soru kutusu, "Gönder" düğmesi ve altında karakter sayacı.</summary>
    private Panel AltBolum()
    {
        var panel = new Panel { Dock = DockStyle.Bottom, Height = 108, BackColor = Tema.Kart, Padding = new Padding(24, 14, 24, 8) };
        panel.Paint += (_, e) =>
        {
            using var kalem = new Pen(Tema.Kenar);
            e.Graphics.DrawLine(kalem, 0, 0, panel.Width, 0);
        };

        var tablo = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = Tema.Kart };
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tablo.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var kutu = new KutuCercevesi(_soru) { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 12, 0) };
        _gonder.Anchor = AnchorStyles.Top | AnchorStyles.Bottom;
        _gonder.Margin = new Padding(0);
        _gonder.MinimumSize = new Size(110, 0);

        tablo.Controls.Add(kutu, 0, 0);
        tablo.Controls.Add(_gonder, 1, 0);
        tablo.Controls.Add(_karakterSayaci, 0, 1);
        panel.Controls.Add(tablo);
        return panel;
    }

    /// <summary>Mesajların yerleşebileceği genişlik. Kaydırma çubuğunun yeri her zaman ayrılır; böylece çubuk çıktığında balonlar kaymaz.</summary>
    private int AlanGenisligi => _mesajlar.Width - _mesajlar.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth;

    /// <summary>Pencere boyutu değiştiğinde balonları ve örnek soruları yeni genişliğe göre yerleştirir.</summary>
    private void MesajlariBoyutla()
    {
        _mesajlar.SuspendLayout();
        foreach (Control kontrol in _mesajlar.Controls)
        {
            if (kontrol is MesajBalonu balon)
                balon.Boyutla(AlanGenisligi);
            else
                kontrol.MaximumSize = new Size(AlanGenisligi, 0);
        }
        _mesajlar.ResumeLayout();
    }

    // ---------- Mesajlar ----------

    /// <summary>Karşılama mesajı ve tıklanınca gönderilen örnek sorular gösterilir.</summary>
    private void KarsilamayiGoster()
    {
        MesajEkle(KarsilamaMetni, kullanicininMesaji: false);

        _oneriler = new FlowLayoutPanel { AutoSize = true, MaximumSize = new Size(AlanGenisligi, 0), BackColor = Tema.Kart, Margin = new Padding(0, 0, 0, 12) };
        foreach (string ornek in OrnekSorular)
        {
            Button oneri = Tema.YeniDugme(ornek, DugmeTuru.Ikincil);
            oneri.Margin = new Padding(0, 0, 8, 8);
            oneri.Click += (_, _) =>
            {
                _soru.Text = ornek;
                Gonder();
            };
            _oneriler.Controls.Add(oneri);
        }
        _mesajlar.Controls.Add(_oneriler);
    }

    /// <summary>Sohbete yeni bir mesaj balonu ekler ve görünür olacak şekilde kaydırır.</summary>
    private MesajBalonu MesajEkle(string metin, bool kullanicininMesaji)
    {
        var balon = new MesajBalonu(metin, kullanicininMesaji);
        balon.Boyutla(AlanGenisligi);
        _mesajlar.Controls.Add(balon);
        MesajaKaydir(balon);
        return balon;
    }

    /// <summary>
    /// Yeni mesajı gösterir: mesaj alana sığıyorsa sohbetin en altına kaydırılır;
    /// sığmayacak kadar uzunsa mesajın başı en üstte görünür ve okumaya baştan başlanır.
    /// </summary>
    private void MesajaKaydir(MesajBalonu balon)
    {
        _mesajlar.PerformLayout();   // balonun yeri kaydırmadan önce hesaplanmış olmalı
        bool sigiyor = balon.Height + balon.Margin.Bottom + _mesajlar.Padding.Vertical <= _mesajlar.ClientSize.Height;
        int balonUstu = balon.Top - _mesajlar.AutoScrollPosition.Y;   // kaydırmadan bağımsız konum
        int hedef = sigiyor ? _mesajlar.DisplayRectangle.Height : balonUstu - _mesajlar.Padding.Top;
        _mesajlar.AutoScrollPosition = new Point(0, hedef);   // en alttan fazlası verilirse en alta kaydırılır
    }

    /// <summary>Bir mesaj balonunu sohbetten kaldırır.</summary>
    private void MesajKaldir(Control mesaj)
    {
        _mesajlar.Controls.Remove(mesaj);
        mesaj.Dispose();
    }

    /// <summary>Soruyu gönderir; yanıt gelene kadar "Yanıt hazırlanıyor" balonu gösterilir ve soru kutusu kilitlenir.</summary>
    private async void Gonder()
    {
        string soru = _soru.Text.Trim();
        if (soru.Length == 0 || !_gonder.Enabled)
            return;

        if (_oneriler is not null)
        {
            MesajKaldir(_oneriler);
            _oneriler = null;
        }

        MesajBalonu soruBalonu = MesajEkle(soru, kullanicininMesaji: true);
        MesajBalonu bekleme = MesajEkle("Yanıt hazırlanıyor...", kullanicininMesaji: false);
        bekleme.ForeColor = Tema.SolukYazi;
        _soru.Clear();
        Mesgul(true);

        try
        {
            string yanit = await _asistan.SorAsync(soru);
            if (IsDisposed)
                return;   // yanıt beklenirken oturum kapatıldıysa
            MesajKaldir(bekleme);
            MesajEkle(Metinler.DuzMetin(yanit), kullanicininMesaji: false);
        }
        catch (Exception ex)
        {
            if (IsDisposed)
                return;
            // Soru gönderilemediyse balonlar kaldırılır ve soru tekrar denenebilmesi için kutuya geri yazılır
            MesajKaldir(bekleme);
            MesajKaldir(soruBalonu);
            _soru.Text = soru;
            Mesaj.Hata(ex);
        }

        Mesgul(false);
        HakBilgisiniGuncelle();
        _soru.Focus();
    }

    /// <summary>Onay alınırsa sohbet geçmişi silinir ve karşılama yeniden gösterilir.</summary>
    private void YeniSohbet()
    {
        if (_oneriler is not null)
            return;   // henüz soru sorulmadıysa temizlenecek bir şey yok
        if (!Mesaj.Onay("Sohbet geçmişi silinecek. Yeni sohbet başlatılsın mı?\n(Kalan soru hakkı değişmez.)"))
            return;

        _asistan.SohbetiTemizle();
        while (_mesajlar.Controls.Count > 0)
            MesajKaldir(_mesajlar.Controls[0]);
        KarsilamayiGoster();
    }

    // ---------- Durum bilgileri ----------

    /// <summary>Yanıt beklenirken soru kutusu ve Gönder düğmesi kilitlenir.</summary>
    private void Mesgul(bool mesgul)
    {
        _soru.ReadOnly = mesgul;
        _gonder.Enabled = !mesgul && _asistan.KalanSoruHakki > 0;
    }

    /// <summary>Kalan soru hakkı yazılır; hak azaldıysa kırmızı olur, bittiyse Gönder kapanır.</summary>
    private void HakBilgisiniGuncelle()
    {
        int kalan = _asistan.KalanSoruHakki;
        _kalanHak.Text = kalan > 0 ? $"Kalan soru hakkı: {kalan}" : "Soru hakkı doldu";
        _kalanHak.ForeColor = kalan > 3 ? Tema.SolukYazi : Tema.Tehlike;
        _gonder.Enabled = kalan > 0;
    }

    /// <summary>Yazılan karakter sayısı gösterilir; sınır aşılırsa kırmızı olur.</summary>
    private void KarakterSayaciniGuncelle()
    {
        int uzunluk = _soru.Text.Trim().Length;
        _karakterSayaci.Text = $"{uzunluk} / {_asistan.MaksimumSoruUzunlugu} karakter   ·   " +
                               "Enter ile gönderilir, Shift + Enter ile alt satıra geçilir.";
        _karakterSayaci.ForeColor = uzunluk > _asistan.MaksimumSoruUzunlugu ? Tema.Tehlike : Tema.SolukYazi;
    }

    /// <summary>Enter soruyu gönderir; Shift + Enter alt satıra geçer.</summary>
    private void SoruKutusuTusBasildi(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter && !e.Shift)
        {
            e.SuppressKeyPress = true;
            Gonder();
        }
    }
}
