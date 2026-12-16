using System.Globalization;
using SurucuKursu.Business;
using SurucuKursu.Business.Common;
using SurucuKursu.Business.Planlama;
using SurucuKursu.Entities.Entities;
using SurucuKursu.Entities.Enums;
using SurucuKursu.UI.Ortak;

namespace SurucuKursu.UI.Ekranlar;

/// <summary>
/// Haftalık ders takvimi.
///  - Yönetici / sekreter ("Ders Takvimi"): tüm dersler, eğitmene göre süzme, ders planlama
///    (düğme veya boş saate çift tıklama) ve görünen haftanın otomatik planlanması.
///  - Eğitmen ("Derslerim"): yalnızca kendi dersleri; derse tıklanarak tamamlanır ve değerlendirilir.
/// Görünen haftanın programı (gün, saat, kursiyer, araç) "Programı Yazdır" ile çıktı alınabilir.
/// </summary>
public class DersTakvimiSayfasi : UserControl
{
    private static readonly CultureInfo Turkce = new("tr-TR");

    private readonly Oturum _oturum;
    private readonly bool _sadeceKendi;
    private readonly bool _planlayabilir;
    private readonly HaftalikTakvim _takvim;
    private readonly Label _haftaEtiketi;
    private readonly Label _ozet;
    private readonly ComboBox? _egitmenFiltresi;
    private List<DireksiyonDersi> _dersler = new();   // takvimde görünen haftanın dersleri

    /// <summary>Takvim sayfası kurulur; planlama, sürükleme ve otomatik planlama yalnızca yetkili rollere açılır.</summary>
    public DersTakvimiSayfasi(Oturum oturum, bool sadeceKendi)
    {
        _oturum = oturum;
        _sadeceKendi = sadeceKendi;
        _planlayabilir = !sadeceKendi && oturum.YetkisiVar(Yetki.DersPlanla);
        BackColor = Tema.Arkaplan;
        Font = Tema.Govde;

        _haftaEtiketi = new Label { AutoSize = true, Font = Tema.AltBaslik, ForeColor = Tema.Yazi, Margin = new Padding(16, 6, 0, 0) };
        _ozet = new Label { Dock = DockStyle.Fill, ForeColor = Tema.SolukYazi, Font = Tema.Kucuk, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(8, 0, 0, 0) };
        _takvim = new HaftalikTakvim { Dock = DockStyle.Fill };
        _takvim.OgeTiklandi += oge => DersAc(oge.Id);
        if (_planlayabilir)
        {
            _takvim.BosSaatSecildi += zaman => Planla(zaman);
            _takvim.OgeTasindi += (oge, yeniBaslangic) => DersiTasi(oge.Id, yeniBaslangic);
        }
        if (!sadeceKendi)
        {
            _egitmenFiltresi = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _egitmenFiltresi.SelectedIndexChanged += (_, _) => Yukle();
        }

        Controls.Add(TakvimKarti());
        Controls.Add(new Panel { Dock = DockStyle.Top, Height = 16 });
        Controls.Add(UstKart());
    }

    /// <summary>Üst kart: solda hafta gezinme ve hafta başlığı, sağda eğitmen filtresi, "Programı Yazdır" ve "Ders Planla".</summary>
    private KartPanel UstKart()
    {
        Button onceki = OkDugmesi(Tema.Simgeler.Geri, -7);
        Button sonraki = OkDugmesi(Tema.Simgeler.Ileri, 7);
        Button bugun = Tema.YeniDugme("Bugün", DugmeTuru.Ikincil);
        bugun.Click += (_, _) => { _takvim.HaftaBasi = DateTime.Today; Yukle(); };
        bugun.Margin = sonraki.Margin = new Padding(6, 0, 0, 0);

        var sol = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Dock = DockStyle.Fill, Margin = new Padding(0) };
        sol.Controls.AddRange(new Control[] { onceki, bugun, sonraki, _haftaEtiketi });

        var sag = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Anchor = AnchorStyles.Right, Margin = new Padding(0) };
        if (_egitmenFiltresi is not null)
            sag.Controls.Add(new KutuCercevesi(_egitmenFiltresi) { Width = 190, Margin = new Padding(4, 0, 8, 0) });
        Button yazdir = Tema.YeniDugme("Programı Yazdır", DugmeTuru.Ikincil);
        yazdir.Margin = new Padding(0, 0, 8, 0);
        yazdir.Click += (_, _) => ProgramiYazdir();
        sag.Controls.Add(yazdir);
        if (_planlayabilir)
        {
            Button otomatik = Tema.YeniDugme("Haftayı Otomatik Planla", DugmeTuru.Ikincil);
            otomatik.Margin = new Padding(0, 0, 8, 0);
            otomatik.Click += (_, _) => OtomatikPlanla();
            sag.Controls.Add(otomatik);

            Button planla = Tema.YeniDugme("+  Ders Planla", DugmeTuru.Birincil);
            planla.Click += (_, _) => Planla(null);
            sag.Controls.Add(planla);
        }

        var duzen = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, BackColor = Tema.Kart };
        duzen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        duzen.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        duzen.Controls.Add(sol, 0, 0);
        duzen.Controls.Add(sag, 1, 0);
        var kart = new KartPanel { Dock = DockStyle.Top, Height = 70, Padding = new Padding(16, 15, 16, 15) };
        kart.Controls.Add(duzen);
        return kart;
    }

    /// <summary>Haftayı verilen gün kadar ileri veya geri alan simgeli kare düğme.</summary>
    private Button OkDugmesi(string simge, int gun)
    {
        Button dugme = Tema.YeniDugme(simge, DugmeTuru.Ikincil);
        dugme.AutoSize = false;
        dugme.MinimumSize = Size.Empty;
        dugme.Size = new Size(40, 36);
        dugme.Padding = Padding.Empty;
        dugme.Font = Tema.Simge(10F);
        dugme.Click += (_, _) => HaftaDegistir(gun);
        return dugme;
    }

    /// <summary>Takvim kartı: haftalık takvim, altında haftanın özeti ve durum renklerinin açıklaması.</summary>
    private KartPanel TakvimKarti()
    {
        var altSatir = new Panel { Dock = DockStyle.Bottom, Height = 32 };
        altSatir.Controls.Add(_ozet);
        altSatir.Controls.Add(RenkAciklamasi());

        var kart = new KartPanel { Dock = DockStyle.Fill, Padding = new Padding(12, 12, 12, 4) };
        kart.Controls.Add(_takvim);
        kart.Controls.Add(altSatir);
        return kart;
    }

    /// <summary>Her ders durumunun adı, takvimdeki rengiyle yazılır.</summary>
    private static FlowLayoutPanel RenkAciklamasi()
    {
        var panel = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, WrapContents = false, Padding = new Padding(0, 8, 0, 0) };
        foreach (DersDurumu durum in new[] { DersDurumu.Planlandi, DersDurumu.Tamamlandi, DersDurumu.Gelmedi, DersDurumu.IptalEdildi })
            panel.Controls.Add(new Label
            {
                Text = Metinler.DersDurumuMetni(durum),
                ForeColor = Metinler.DersRengi(durum),
                Font = Tema.KucukKalin,
                AutoSize = true,
                Margin = new Padding(0, 0, 14, 0)
            });
        return panel;
    }

    /// <summary>Sayfa açılınca eğitmen listesi doldurulur ve haftanın dersleri yüklenir.</summary>
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        if (_egitmenFiltresi is not null)
        {
            try
            {
                using var s = new Servisler(_oturum);
                _egitmenFiltresi.Items.Add(new Metinler.Secenek<int>("Tüm eğitmenler", 0));
                _egitmenFiltresi.Items.AddRange(s.Egitmen.Listele().Where(x => x.Aktif)
                    .Select(x => new Metinler.Secenek<int>(x.AdSoyad, x.Id)).ToArray());
                _egitmenFiltresi.SelectedIndex = 0;   // Yukle'yi tetikler
                return;
            }
            catch (Exception ex) { Mesaj.Hata(ex); }
        }
        Yukle();
    }

    /// <summary>Takvimi verilen gün kadar ileri veya geri alır (bir hafta için 7 gün).</summary>
    private void HaftaDegistir(int gun)
    {
        _takvim.HaftaBasi = _takvim.HaftaBasi.AddDays(gun);
        Yukle();
    }

    /// <summary>Görünen haftanın derslerini okur ve takvime verir.</summary>
    private void Yukle()
    {
        try
        {
            DateTime bas = _takvim.HaftaBasi, son = _takvim.HaftaSonu;
            _haftaEtiketi.Text = bas.Month == son.AddDays(-1).Month
                ? $"{bas.Day} – {son.AddDays(-1).ToString("d MMMM yyyy", Turkce)}"
                : $"{bas.ToString("d MMMM", Turkce)} – {son.AddDays(-1).ToString("d MMMM yyyy", Turkce)}";

            using var s = new Servisler(_oturum);
            List<DireksiyonDersi> dersler = _sadeceKendi
                ? s.Ders.KendiDerslerim().Where(d => d.BaslangicZamani >= bas && d.BaslangicZamani < son).ToList()
                : s.Ders.TarihAraligindakiler(bas, son);

            if (_egitmenFiltresi?.SelectedItem is Metinler.Secenek<int> { Deger: > 0 } f)
                dersler = dersler.Where(d => d.EgitmenId == f.Deger).ToList();
            _dersler = dersler;

            bool egitmenGorunumu = _oturum.Rol == KullaniciRolu.Egitmen;
            _takvim.OgeleriAyarla(dersler.Select(d => new TakvimOgesi(
                d.Id, d.BaslangicZamani, d.BitisZamani,
                Baslik: _oturum.Rol == KullaniciRolu.Kursiyer ? d.Egitmen?.AdSoyad ?? "" : d.Kursiyer?.AdSoyad ?? "",
                AltBaslik: egitmenGorunumu ? $"{d.Arac?.Plaka}" : $"{d.Egitmen?.AdSoyad} · {d.Arac?.Plaka}",
                Renk: Metinler.DersRengi(d.Durum),
                Soluk: d.Durum == DersDurumu.IptalEdildi,
                Tasinabilir: _planlayabilir && d.Durum == DersDurumu.Planlandi && d.BaslangicZamani > DateTime.Now)));

            _ozet.Text = $"Bu hafta {dersler.Count} ders   ·   " +
                         $"{dersler.Count(d => d.Durum == DersDurumu.Planlandi)} planlı   ·   " +
                         $"{dersler.Count(d => d.Durum == DersDurumu.Tamamlandi)} tamamlandı   ·   " +
                         $"{dersler.Count(d => d.Durum == DersDurumu.Gelmedi)} gelmedi" +
                         (_planlayabilir ? "      ·   Çift tıklayarak ders ekleyebilir, sürükleyerek taşıyabilirsiniz." : "");
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }

    // ---------- Program çıktısı ----------

    /// <summary>Görünen haftanın programını hazırlar ve baskı önizlemesini açar; ders yoksa bilgi verir.</summary>
    private void ProgramiYazdir()
    {
        RaporTablosu program = ProgramTablosu();
        if (program.Satirlar.Count == 0)
            Mesaj.Bilgi("Bu hafta yazdırılacak ders yok.");
        else
            RaporYazdirici.OnizlemeGoster(this, program);
    }

    /// <summary>
    /// Görünen haftanın programı: iptal edilenler hariç dersler, saat sırasıyla. Gün adı yalnızca o günün
    /// ilk satırına yazılır. Tüm eğitmenler gösteriliyorsa eğitmen sütunu da eklenir.
    /// </summary>
    private RaporTablosu ProgramTablosu()
    {
        string? secilenEgitmen = _egitmenFiltresi?.SelectedItem is Metinler.Secenek<int> { Deger: > 0 } f ? f.Metin : null;
        string kimin = _sadeceKendi ? _oturum.GorunenAd : secilenEgitmen ?? "Tüm eğitmenler";
        bool egitmenSutunu = !_sadeceKendi && secilenEgitmen is null;

        var sutunlar = new List<RaporSutunu> { new("Gün"), new("Saat"), new("Kursiyer"), new("Kursiyer telefonu"), new("Araç") };
        if (egitmenSutunu)
            sutunlar.Add(new RaporSutunu("Eğitmen"));
        var program = new RaporTablosu($"Haftalık ders programı - {kimin}", _haftaEtiketi.Text, sutunlar.ToArray());

        List<DireksiyonDersi> dersler = _dersler.Where(d => d.Durum != DersDurumu.IptalEdildi)
                                                .OrderBy(d => d.BaslangicZamani).ToList();
        DateTime? oncekiGun = null;
        foreach (DireksiyonDersi d in dersler)
        {
            string gun = d.BaslangicZamani.Date == oncekiGun ? "" : d.BaslangicZamani.ToString("dddd dd.MM", Turkce);
            oncekiGun = d.BaslangicZamani.Date;

            var hucreler = new List<string>
            {
                gun,
                $"{d.BaslangicZamani:HH:mm} - {d.BitisZamani:HH:mm}",
                d.Kursiyer?.AdSoyad ?? "",
                d.Kursiyer is null ? "" : Metinler.Telefon(d.Kursiyer.Telefon),
                d.Arac is null ? "" : $"{d.Arac.Plaka} ({d.Arac.Marka} {d.Arac.Model})"
            };
            if (egitmenSutunu)
                hucreler.Add(d.Egitmen?.AdSoyad ?? "");
            program.SatirEkle(hucreler.ToArray());
        }

        program.Ozet = $"Toplam {dersler.Count} ders, {dersler.Sum(d => d.SureDakika) / 60.0:0.#} saat";
        return program;
    }

    /// <summary>Derse tıklanınca ders bilgileri penceresi açılır; bir değişiklik olduysa takvim yenilenir.</summary>
    private void DersAc(int dersId)
    {
        try
        {
            using var form = new DersDetayForm(_oturum, dersId);
            if (form.ShowDialog(this) == DialogResult.OK && form.Degisti)
                Yukle();
        }
        catch (Exception ex) { Mesaj.Hata(ex); }
    }

    /// <summary>Görünen haftanın derslerini otomatik önerir; önizlemede onaylananlar kaydedilir.</summary>
    private void OtomatikPlanla()
    {
        try
        {
            PlanlamaSonucu plan;
            using (var s = new Servisler(_oturum))
                plan = s.Ders.HaftayiPlanla(_takvim.HaftaBasi);

            if (plan.Oneriler.Count == 0)
            {
                Mesaj.Bilgi("Bu hafta için önerilecek ders bulunamadı." +
                            (plan.Uyarilar.Count > 0 ? "\n\n" + string.Join("\n", plan.Uyarilar) : ""));
                return;
            }

            using var form = new OtomatikPlanForm(_oturum, plan, _haftaEtiketi.Text);
            if (form.ShowDialog(this) != DialogResult.OK || form.Sonuc is not OneriKayitSonucu sonuc)
                return;

            Yukle();
            Mesaj.Bilgi($"{sonuc.Kaydedilen} ders kaydedildi." +
                        (sonuc.Atlananlar.Count > 0 ? "\n\nKaydedilemeyenler:\n" + string.Join("\n", sonuc.Atlananlar) : ""));
        }
        catch (Exception ex) { Mesaj.Hata(ex); }
    }

    /// <summary>
    /// Sürüklenip bırakılan dersi yeni zamanına taşır. Taşınamazsa nedeni gösterilir; her iki durumda da
    /// takvim veritabanından yeniden okunur, böylece ders ya yeni yerinde ya da eski yerinde görünür.
    /// </summary>
    private void DersiTasi(int dersId, DateTime yeniBaslangic)
    {
        try
        {
            string? bilgi;
            using (var s = new Servisler(_oturum))
                bilgi = s.Ders.DersiTasi(dersId, yeniBaslangic);
            Yukle();
            if (bilgi is not null)
                Mesaj.Bilgi(bilgi);
        }
        catch (Exception ex)
        {
            Yukle();
            Mesaj.Hata(ex);
        }
    }

    /// <summary>Ders planlama penceresini açar; çift tıklanan saat varsa başlangıç olarak verilir.</summary>
    private void Planla(DateTime? zaman)
    {
        try
        {
            using var form = new DersForm(_oturum, null, zaman);
            if (form.ShowDialog(this) == DialogResult.OK)
                Yukle();
        }
        catch (Exception ex) { Mesaj.Hata(ex); }
    }
}
