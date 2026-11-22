using SurucuKursu.Business.Common;
using SurucuKursu.DataAccess.Repositories;
using SurucuKursu.Entities.Entities;

namespace SurucuKursu.Business.Services;

public class EhliyetSinifiServisi : ServisBase<EhliyetSinifi>
{
    public EhliyetSinifiServisi(IRepository<EhliyetSinifi> repo, Oturum? oturum) : base(repo, oturum)
    {
    }

    protected override string VarlikAdi => "Ehliyet sınıfı";
    protected override Yetki OkumaYetkisi => Yetki.TanimGoruntule;
    protected override Yetki YazmaYetkisi => Yetki.TanimYonet;

    protected override List<EhliyetSinifi> TumKayitlar() => Repo.Sorgula().OrderBy(s => s.Kod).ToList();

    protected override void OrtakKontrol(EhliyetSinifi sinif)
    {
        if (Repo.VarMi(s => s.Kod == sinif.Kod && s.Id != sinif.Id))
            throw new IsKuraliException($"'{sinif.Kod}' kodlu bir ehliyet sınıfı zaten var.");
    }

    protected override void SilmeOncesiKontrol(EhliyetSinifi sinif)
    {
        bool kullaniliyor = Repo.Sorgula()
            .Where(s => s.Id == sinif.Id)
            .Select(s => s.Kursiyerler.Any() || s.Araclar.Any())
            .First();

        if (kullaniliyor)
            throw new IsKuraliException("Bu sınıfa kayıtlı kursiyer veya araç olduğu için silinemez.");
    }
}
