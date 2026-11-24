using SurucuKursu.Business;
using SurucuKursu.Business.Common;
using SurucuKursu.Entities.Entities;
using SurucuKursu.Entities.Enums;
using SurucuKursu.UI.Ortak;

namespace SurucuKursu.UI.Ekranlar;

/// <summary>
/// Kursiyerin kendi ödemeleri ve borcu (kursiyer hesabıyla giriş yapınca, yalnızca görüntüleme).
/// Ödemeyi kursiyer masada (POS cihazı veya nakit) yapar; sekreterin/yöneticinin girdiği her ödeme
/// burada görünür ve kalan borç güncellenir.
/// </summary>
public class OdemelerimSayfasi : ListeSayfasi<OdemeSatiri>
{
    private decimal _ucret, _odenen;

    public OdemelerimSayfasi(Oturum oturum) : base(oturum)
    {
    }

    protected override string KayitAdi => "ödeme";

    protected override List<OdemeSatiri> SatirlariGetir(Servisler servisler, string arama)
    {
        Kursiyer ben = servisler.Kursiyer.KendiBilgilerim();
        _ucret = ben.EhliyetSinifi?.Ucret ?? 0;
        _odenen = ben.ToplamOdenen;

        return servisler.Odeme.KendiOdemelerim()
            .Where(o => arama == "" || Metinler.Icerir(o.Aciklama, arama) || Metinler.Icerir(Metinler.OdemeTipiMetni(o.OdemeTipi), arama))
            .Select(OdemeSatiri.Olustur)
            .ToList();
    }

    protected override string SayacMetni(List<OdemeSatiri> satirlar)
    {
        decimal kalan = Math.Max(0, _ucret - _odenen);
        return $"Kurs ücreti: {Metinler.Para(_ucret)}   ·   Ödenen: {Metinler.Para(_odenen)}   ·   " +
               (kalan > 0 ? $"Kalan borç: {Metinler.Para(kalan)}  (ödemeler kurs ofisinde yapılır)" : "Kurs ücretinin tamamı ödendi ✓");
    }

    protected override bool AyniKayit(OdemeSatiri a, OdemeSatiri b) => a.Id == b.Id;

    protected override void SutunlariDuzenle(DataGridView tablo)
    {
        // Kendi ödemeleri olduğu için kişi sütunlarına gerek yok
        tablo.Columns[nameof(OdemeSatiri.Kursiyer)]!.Visible = false;
        tablo.Columns[nameof(OdemeSatiri.TcNo)]!.Visible = false;
        tablo.Columns[nameof(OdemeSatiri.Tarih)]!.DefaultCellStyle.Format = "dd.MM.yyyy";
        DataGridViewColumn tutar = tablo.Columns[nameof(OdemeSatiri.Tutar)]!;
        tutar.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        tutar.DefaultCellStyle.ForeColor = Tema.Basari;
        tutar.DefaultCellStyle.Font = Tema.GovdeKalin;
        tablo.Columns[nameof(OdemeSatiri.Aciklama)]!.FillWeight = 180;
    }

    protected override Color? RozetRengi(string sutunAdi, OdemeSatiri satir) =>
        sutunAdi != nameof(OdemeSatiri.Tip) ? null : satir.TipDegeri switch
        {
            OdemeTipi.KrediKarti => Tema.Mor,
            OdemeTipi.Havale => Tema.Birincil,
            _ => Tema.Basari
        };
}
