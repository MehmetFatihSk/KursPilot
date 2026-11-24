using System.Globalization;
using SurucuKursu.Business;
using SurucuKursu.Business.Common;
using SurucuKursu.Entities.Entities;
using SurucuKursu.Entities.Enums;
using SurucuKursu.UI.Ortak;

namespace SurucuKursu.UI.Ekranlar;

/// <summary>
/// Haftalık ders takvimi.
///  • Yönetici / sekreter ("Ders Takvimi"): tüm dersler, eğitmene göre süzme, ders planlama
///    (düğme veya boş saate çift tıklama).
///  • Eğitmen ("Derslerim"): yalnızca kendi dersleri; derse tıklayıp tamamlar ve değerlendirir.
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

    public DersTakvimiSayfasi(Oturum oturum, bool sadeceKendi)
    {
        _oturum = oturum;
        _sadeceKendi = sadeceKendi;
        _planlayabilir = !sadeceKendi && oturum.YetkisiVar(Yetki.DersPlanla);
        BackColor = Tema.Arkaplan;
        Font = Tema.Govde;

        // --- Üst kart: hafta gezinme | filtre, açıklama | planla ---
        Button onceki = Tema.YeniDugme("‹", DugmeTuru.Ikincil);
        Button bugun = Tema.YeniDugme("Bugün", DugmeTuru.Ikincil);
        Button sonraki = Tema.YeniDugme("›", DugmeTuru.Ikincil);
        foreach (Button ok in new[] { onceki, sonraki })
        {
            ok.AutoSize = false;
            ok.MinimumSize = Size.Empty;
            ok.Size = new Size(40, 36);
            ok.Padding = Padding.Empty;
            ok.Font = Tema.AltBaslik;
        }
        onceki.Click += (_, _) => HaftaDegistir(-7);
        sonraki.Click += (_, _) => HaftaDegistir(7);
        bugun.Click += (_, _) => { _takvim!.HaftaBasi = DateTime.Today; Yukle(); };
        bugun.Margin = sonraki.Margin = new Padding(6, 0, 0, 0);

        _haftaEtiketi = new Label { AutoSize = true, Font = Tema.AltBaslik, ForeColor = Tema.Yazi, Margin = new Padding(16, 6, 0, 0) };

        var sol = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Dock = DockStyle.Fill, Margin = new Padding(0) };
        sol.Controls.AddRange(new Control[] { onceki, bugun, sonraki, _haftaEtiketi });

        var sag = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Anchor = AnchorStyles.Right, Margin = new Padding(0) };

        // Renk açıklaması (alt satırda, özetin sağında)
        var aciklama = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, WrapContents = false, Padding = new Padding(0, 8, 0, 0) };
        foreach (DersDurumu durum in new[] { DersDurumu.Planlandi, DersDurumu.Tamamlandi, DersDurumu.Gelmedi, DersDurumu.IptalEdildi })
            aciklama.Controls.Add(new Label
            {
                Text = "●  " + Metinler.DersDurumuMetni(durum),
                ForeColor = Metinler.DersRengi(durum),
                Font = Tema.KucukKalin,
                AutoSize = true,
                Margin = new Padding(0, 0, 14, 0)
            });

        if (!sadeceKendi)
        {
            _egitmenFiltresi = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _egitmenFiltresi.SelectedIndexChanged += (_, _) => Yukle();
            sag.Controls.Add(new KutuCercevesi(_egitmenFiltresi) { Width = 190, Margin = new Padding(4, 0, 8, 0) });
        }
        if (_planlayabilir)
        {
            Button planla = Tema.YeniDugme("+  Ders Planla", DugmeTuru.Birincil);
            planla.Click += (_, _) => Planla(null);
            sag.Controls.Add(planla);
        }

        var ustDuzen = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, BackColor = Tema.Kart };
        ustDuzen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ustDuzen.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        ustDuzen.Controls.Add(sol, 0, 0);
        ustDuzen.Controls.Add(sag, 1, 0);
        var ustKart = new KartPanel { Dock = DockStyle.Top, Height = 70, Padding = new Padding(16, 15, 16, 15) };
        ustKart.Controls.Add(ustDuzen);

        // --- Takvim kartı ---
        _takvim = new HaftalikTakvim { Dock = DockStyle.Fill };
        _takvim.OgeTiklandi += oge => DersAc(oge.Id);
        if (_planlayabilir)
            _takvim.BosSaatSecildi += zaman => Planla(zaman);

        _ozet = new Label { Dock = DockStyle.Fill, ForeColor = Tema.SolukYazi, Font = Tema.Kucuk, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(8, 0, 0, 0) };
        var altSatir = new Panel { Dock = DockStyle.Bottom, Height = 32 };
        altSatir.Controls.Add(_ozet);
        altSatir.Controls.Add(aciklama);
        var takvimKarti = new KartPanel { Dock = DockStyle.Fill, Padding = new Padding(12, 12, 12, 4) };
        takvimKarti.Controls.Add(_takvim);
        takvimKarti.Controls.Add(altSatir);

        Controls.Add(takvimKarti);
        Controls.Add(new Panel { Dock = DockStyle.Top, Height = 16 });
        Controls.Add(ustKart);
    }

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

            bool egitmenGorunumu = _oturum.Rol == KullaniciRolu.Egitmen;
            _takvim.OgeleriAyarla(dersler.Select(d => new TakvimOgesi(
                d.Id, d.BaslangicZamani, d.BitisZamani,
                Baslik: _oturum.Rol == KullaniciRolu.Kursiyer ? d.Egitmen?.AdSoyad ?? "" : d.Kursiyer?.AdSoyad ?? "",
                AltBaslik: egitmenGorunumu ? $"{d.Arac?.Plaka}" : $"{d.Egitmen?.AdSoyad} · {d.Arac?.Plaka}",
                Renk: Metinler.DersRengi(d.Durum),
                Soluk: d.Durum == DersDurumu.IptalEdildi)));

            _ozet.Text = $"Bu hafta {dersler.Count} ders   ·   " +
                         $"{dersler.Count(d => d.Durum == DersDurumu.Planlandi)} planlı   ·   " +
                         $"{dersler.Count(d => d.Durum == DersDurumu.Tamamlandi)} tamamlandı   ·   " +
                         $"{dersler.Count(d => d.Durum == DersDurumu.Gelmedi)} gelmedi" +
                         (_planlayabilir ? "      ·   Boş saate çift tıklayarak ders planlayabilirsiniz." : "");
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }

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
