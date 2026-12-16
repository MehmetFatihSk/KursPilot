using SurucuKursu.Business;
using SurucuKursu.Business.Common;

namespace SurucuKursu.UI.Ortak;

/// <summary>
/// Liste ekranlarının (kursiyerler, eğitmenler, araçlar...) ortak atası.
/// Üstte arama/filtre/düğme kartı, altta tablo kartı ve kayıt sayısı bulunur.
/// Alt sınıf yalnızca satırları getirir ve düğmelerini ekler (Template Method + generic).
/// Durum gibi sütunlar <see cref="RozetRengi"/> ile renkli rozet olarak çizilir.
/// DevExpress'e geçildiğinde DataGridView yerine GridControl kullanılacak; arama, gruplama ve
/// Excel'e aktarma oradan hazır gelecek.
/// </summary>
/// <typeparam name="TSatir">Tabloda bir satırı temsil eden sınıf (gösterime uygun alanlar).</typeparam>
public abstract class ListeSayfasi<TSatir> : UserControl where TSatir : class
{
    protected readonly Oturum Oturum;
    protected readonly DataGridView Tablo;
    private readonly TextBox _arama;
    private readonly FlowLayoutPanel _filtreler;
    private readonly FlowLayoutPanel _ikincilDugmeler;
    private readonly FlowLayoutPanel _birincilDugmeler;
    private readonly Label _sayac;
    private readonly List<(Button Dugme, bool SecimGerekli)> _dugmeler = new();

    /// <summary>Liste sayfası kurulur: üstte arama ve düğmeler, ortada tablo, altta kayıt sayacı.</summary>
    protected ListeSayfasi(Oturum oturum)
    {
        Oturum = oturum;
        Font = Tema.Govde;
        BackColor = Tema.Arkaplan;

        _arama = new TextBox { PlaceholderText = "Ara..." };
        _arama.TextChanged += (_, _) => Yenile();
        _filtreler = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Dock = DockStyle.Fill, Margin = new Padding(0) };
        _filtreler.Controls.Add(AramaKutusu());
        _ikincilDugmeler = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Anchor = AnchorStyles.Right, Margin = new Padding(0) };
        _birincilDugmeler = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Anchor = AnchorStyles.Right, Margin = new Padding(0) };

        Tablo = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        Tema.Tablo(Tablo);
        Tablo.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0 && Secili is { } s) SatirAc(s); };
        Tablo.SelectionChanged += (_, _) => DugmeleriGuncelle();
        Tablo.DataBindingComplete += (_, _) => SutunlariDuzenle(Tablo);
        Tablo.CellPainting += RozetCiz;

        _sayac = new Label { Dock = DockStyle.Bottom, Height = 34, ForeColor = Tema.SolukYazi, Font = Tema.Kucuk, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(8, 0, 0, 0) };

        var tabloKarti = new KartPanel { Dock = DockStyle.Fill, Padding = new Padding(12, 10, 12, 4) };
        tabloKarti.Controls.Add(Tablo);
        tabloKarti.Controls.Add(_sayac);

        Controls.Add(tabloKarti);
        Controls.Add(new Panel { Dock = DockStyle.Top, Height = 16, BackColor = Tema.Arkaplan });
        Controls.Add(UstKart());
    }

    /// <summary>Solunda büyüteç simgesi olan arama kutusu.</summary>
    private KutuCercevesi AramaKutusu()
    {
        var kutu = new KutuCercevesi(_arama) { Width = 240, Margin = new Padding(0, 0, 8, 0) };
        var simge = Cizim.SimgeEtiketi(Tema.Simgeler.Ara, 10F, Tema.SolukYazi);
        simge.AutoSize = false;
        simge.Width = 22;
        simge.Dock = DockStyle.Left;
        simge.TextAlign = ContentAlignment.MiddleLeft;
        kutu.Controls.Add(simge);   // metin kutusundan sonra eklendiği için solda yerleşir
        return kutu;
    }

    /// <summary>Üst kart: solda arama ve filtreler, sağda ikincil düğmeler ve en sağda birincil düğme.</summary>
    private KartPanel UstKart()
    {
        var duzen = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = Tema.Kart };
        duzen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        duzen.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        duzen.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        duzen.Controls.Add(_filtreler, 0, 0);
        duzen.Controls.Add(_ikincilDugmeler, 1, 0);
        duzen.Controls.Add(_birincilDugmeler, 2, 0);

        var kart = new KartPanel { Dock = DockStyle.Top, Height = 70, Padding = new Padding(16, 15, 16, 15) };
        kart.Controls.Add(duzen);
        return kart;
    }

    /// <summary>Tabloda seçili satır (yoksa null).</summary>
    protected TSatir? Secili => Tablo.CurrentRow?.DataBoundItem as TSatir;

    /// <summary>Kayıt sayısının yanında görünen ad (ör. "kursiyer").</summary>
    protected abstract string KayitAdi { get; }

    /// <summary>Arama metnine göre satırları getirir.</summary>
    protected abstract List<TSatir> SatirlariGetir(Servisler servisler, string arama);

    /// <summary>Satıra çift tıklanınca (genellikle düzenle veya görüntüle).</summary>
    protected virtual void SatirAc(TSatir satir) { }

    /// <summary>Tablonun altındaki özet metni (ör. "6 ödeme · Toplam 34.000 ₺").</summary>
    protected virtual string SayacMetni(List<TSatir> satirlar) => $"{satirlar.Count} {KayitAdi} listeleniyor";

    /// <summary>Yenilemeden sonra aynı satırı yeniden seçmek için (ör. Id karşılaştırması).</summary>
    protected virtual bool AyniKayit(TSatir a, TSatir b) => a.Equals(b);

    /// <summary>Sütun genişlikleri, biçimler. Varsayılan: hiçbir şey.</summary>
    protected virtual void SutunlariDuzenle(DataGridView tablo) { }

    /// <summary>Bu hücre renkli rozet olarak çizilsin mi? Renk dönerse evet (ör. Durum sütunu).</summary>
    protected virtual Color? RozetRengi(string sutunAdi, TSatir satir) => null;

    /// <summary>Düğme ekler. Birincil düğmeler en sağda durur; secimGerekli: satır seçili değilken pasif.</summary>
    protected void DugmeEkle(string metin, Action islem, bool secimGerekli = false, DugmeTuru tur = DugmeTuru.Ikincil)
    {
        Button dugme = Tema.YeniDugme(metin, tur);
        dugme.Margin = new Padding(8, 0, 0, 0);
        dugme.Click += (_, _) => Calistir(islem);
        (tur == DugmeTuru.Birincil ? _birincilDugmeler : _ikincilDugmeler).Controls.Add(dugme);
        _dugmeler.Add((dugme, secimGerekli));
    }

    /// <summary>
    /// Çoğu ekranda aynı olan düğmeler. Yönetme yetkisi varsa Yeni / Düzenle / Sil,
    /// yoksa yalnızca Görüntüle eklenir. Düzenle ve Görüntüle, <see cref="SatirAc"/>'ı çağırır.
    /// </summary>
    protected void StandartDugmeler(bool yonetebilir, string yeniMetni, Action yeni, Action<TSatir> sil)
    {
        if (yonetebilir)
        {
            DugmeEkle("+  " + yeniMetni, yeni, tur: DugmeTuru.Birincil);
            DugmeEkle("Düzenle", () => SatirAc(Secili!), secimGerekli: true);
            DugmeEkle("Sil", () => sil(Secili!), secimGerekli: true, tur: DugmeTuru.Tehlike);
        }
        else
        {
            DugmeEkle("Görüntüle", () => SatirAc(Secili!), secimGerekli: true);
        }
    }

    /// <summary>Arama kutusunun yanına ek kontrol (ör. filtre kutusu) ekler.</summary>
    protected void AracEkle(Control kontrol)
    {
        kontrol.Margin = new Padding(12, kontrol is CheckBox ? 9 : 0, 0, 0);   // onay kutuları dikeyde ortalanır
        kontrol.ForeColor = Tema.Yazi;
        kontrol.Cursor = Cursors.Hand;
        _filtreler.Controls.Add(kontrol);
    }

    /// <summary>Verileri yeniden okur; mümkünse aynı satırı seçili bırakır.</summary>
    public void Yenile(Func<TSatir, bool>? secilecek = null)
    {
        Calistir(() =>
        {
            TSatir? onceki = Secili;
            using var servisler = new Servisler(Oturum);
            List<TSatir> satirlar = SatirlariGetir(servisler, _arama.Text.Trim());
            Tablo.DataSource = satirlar;
            _sayac.Text = SayacMetni(satirlar);

            secilecek ??= onceki is null ? null : s => AyniKayit(s, onceki);
            if (secilecek is not null)
            {
                foreach (DataGridViewRow satir in Tablo.Rows)
                    if (satir.DataBoundItem is TSatir s && secilecek(s))
                    {
                        Tablo.CurrentCell = satir.Cells.Cast<DataGridViewCell>().First(c => c.Visible);
                        break;
                    }
            }
            DugmeleriGuncelle();
        });
    }

    /// <summary>Sayfa açılınca kayıtlar yüklenir.</summary>
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Yenile();
    }

    /// <summary>Hata çıkarsa ekranı kapatmadan mesaj gösterir.</summary>
    protected void Calistir(Action islem)
    {
        try
        {
            Cursor = Cursors.WaitCursor;
            islem();
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    /// <summary>Seçim gerektiren düğmeler yalnızca bir satır seçiliyken etkin olur.</summary>
    private void DugmeleriGuncelle()
    {
        bool secimVar = Secili is not null;
        foreach (var (dugme, secimGerekli) in _dugmeler)
            dugme.Enabled = !secimGerekli || secimVar;
    }

    /// <summary>Durum sütunlarındaki değerler düz metin yerine renkli rozet olarak çizilir.</summary>
    private void RozetCiz(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.Graphics is null)
            return;
        if (Tablo.Rows[e.RowIndex].DataBoundItem is not TSatir satir)
            return;
        if (RozetRengi(Tablo.Columns[e.ColumnIndex].Name, satir) is not Color renk)
            return;

        // Önce zemin ve çizgiler (seçili satır rengi dahil), sonra metin yerine rozet
        e.PaintBackground(e.CellBounds, (e.State & DataGridViewElementStates.Selected) != 0);
        Cizim.Rozet(e.Graphics, e.CellBounds, e.FormattedValue?.ToString() ?? "", renk, Tema.KucukKalin);
        e.Handled = true;
    }
}
