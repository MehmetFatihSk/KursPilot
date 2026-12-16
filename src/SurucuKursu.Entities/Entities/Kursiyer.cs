using SurucuKursu.Entities.Common;
using SurucuKursu.Entities.Enums;

namespace SurucuKursu.Entities.Entities;

/// <summary>Kursa kayıtlı öğrenci; kişi bilgileri Kisi sınıfından gelir, dersleri, sınavları ve ödemeleri bu sınıfa bağlıdır.</summary>
public class Kursiyer : Kisi
{
    private DateTime _dogumTarihi;

    public DateTime DogumTarihi
    {
        get => _dogumTarihi;
        set
        {
            if (value.Date > DateTime.Today)
                throw new DogrulamaException("Doğum tarihi", "Doğum tarihi bugünden ileri olamaz.");
            _dogumTarihi = value.Date;
        }
    }

    public DateTime KayitTarihi { get; set; } = DateTime.Today;

    public KursiyerDurumu Durum { get; set; } = KursiyerDurumu.Aktif;

    public int EhliyetSinifiId { get; set; }
    public EhliyetSinifi? EhliyetSinifi { get; set; }

    public ICollection<DireksiyonDersi> Dersler { get; set; } = new List<DireksiyonDersi>();
    public ICollection<Sinav> Sinavlar { get; set; } = new List<Sinav>();
    public ICollection<Odeme> Odemeler { get; set; } = new List<Odeme>();

    public override string RolAdi => "Kursiyer";

    /// <summary>Bugünkü yaşı (veritabanına yazılmaz).</summary>
    public int Yas
    {
        get
        {
            var bugun = DateTime.Today;
            int yas = bugun.Year - DogumTarihi.Year;
            if (DogumTarihi.Date > bugun.AddYears(-yas)) yas--;
            return yas;
        }
    }

    /// <summary>Tamamlanmış direksiyon derslerinin toplam süresi (saat).</summary>
    public double TamamlananDireksiyonSaati =>
        Dersler.Where(d => d.Durum == DersDurumu.Tamamlandi).Sum(d => d.SureDakika) / 60.0;

    public decimal ToplamOdenen => Odemeler.Sum(o => o.Tutar);

    /// <summary>Kurs ücretinden kalan borç. Ehliyet sınıfı yüklenmemişse 0 kabul edilir.</summary>
    public decimal KalanBorc => (EhliyetSinifi?.Ucret ?? 0) - ToplamOdenen;
}
