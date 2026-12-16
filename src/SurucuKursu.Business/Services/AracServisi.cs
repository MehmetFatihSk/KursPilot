using Microsoft.EntityFrameworkCore;
using SurucuKursu.Business.Common;
using SurucuKursu.DataAccess.Repositories;
using SurucuKursu.Entities.Entities;

namespace SurucuKursu.Business.Services;

/// <summary>Araç kayıtlarının iş kuralları: plaka benzersizliği, sınıf kontrolü ve silme koşulları.</summary>
public class AracServisi : ServisBase<Arac>
{
    private readonly IRepository<EhliyetSinifi> _sinifRepo;
    private readonly IRepository<Sinav> _sinavRepo;

    /// <summary>Araç işlemleri için gereken tablolar (ehliyet sınıfları, sınavlar) dışarıdan verilir.</summary>
    public AracServisi(IRepository<Arac> repo, IRepository<EhliyetSinifi> sinifRepo, IRepository<Sinav> sinavRepo,
                       Oturum? oturum)
        : base(repo, oturum)
    {
        _sinifRepo = sinifRepo;
        _sinavRepo = sinavRepo;
    }

    protected override string VarlikAdi => "Araç";
    protected override Yetki OkumaYetkisi => Yetki.TanimGoruntule;
    protected override Yetki YazmaYetkisi => Yetki.TanimYonet;

    /// <summary>Araçlar ehliyet sınıflarıyla birlikte, plakaya göre sıralı listelenir.</summary>
    protected override List<Arac> TumKayitlar() =>
        Repo.Sorgula().Include(a => a.EhliyetSinifi).OrderBy(a => a.Plaka).ToList();

    /// <summary>Son bakımı 6 aydan eski veya hiç bakımı girilmemiş araçlar.</summary>
    public List<Arac> BakimiGelenAraclar()
    {
        YetkiGerekli(OkumaYetkisi);
        return Repo.Sorgula().Where(a => a.Aktif).ToList()   // BakimGerekli C# tarafında hesaplanır
            .Where(a => a.BakimGerekli)
            .ToList();
    }

    /// <summary>Aynı plakayla ikinci araç kaydedilemez, araç geçerli bir ehliyet sınıfına bağlı olmalı ve bakım tarihi ileri olamaz.</summary>
    protected override void OrtakKontrol(Arac arac)
    {
        if (Repo.VarMi(a => a.Plaka == arac.Plaka && a.Id != arac.Id))
            throw new IsKuraliException($"{arac.Plaka} plakalı bir araç zaten kayıtlı.");

        if (!_sinifRepo.VarMi(s => s.Id == arac.EhliyetSinifiId))
            throw new IsKuraliException("Lütfen geçerli bir ehliyet sınıfı seçin.");

        if (arac.SonBakimTarihi?.Date > DateTime.Today)
            throw new IsKuraliException("Son bakım tarihi bugünden ileri olamaz.");
    }

    /// <summary>Derste veya sınavda kullanılmış araç silinemez; bunun yerine pasif yapılır.</summary>
    protected override void SilmeOncesiKontrol(Arac arac)
    {
        bool dersiVar = Repo.Sorgula().Where(a => a.Id == arac.Id).Select(a => a.Dersler.Any()).First();
        bool sinaviVar = _sinavRepo.Sorgula().OfType<DireksiyonSinavi>().Any(s => s.AracId == arac.Id);

        if (dersiVar || sinaviVar)
            throw new IsKuraliException(
                "Bu araç derslerde veya sınavlarda kullanıldığı için silinemez. Bunun yerine 'Pasif' yapabilirsiniz.");
    }
}
