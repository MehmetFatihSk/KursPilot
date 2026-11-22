using SurucuKursu.Business.Common;
using SurucuKursu.DataAccess.Repositories;
using SurucuKursu.Entities.Entities;

namespace SurucuKursu.Business.Services;

public class EgitmenServisi : ServisBase<Egitmen>
{
    private readonly IRepository<Kullanici> _kullaniciRepo;

    public EgitmenServisi(IRepository<Egitmen> repo, IRepository<Kullanici> kullaniciRepo, Oturum? oturum)
        : base(repo, oturum)
    {
        _kullaniciRepo = kullaniciRepo;
    }

    protected override string VarlikAdi => "Eğitmen";
    protected override Yetki OkumaYetkisi => Yetki.TanimGoruntule;
    protected override Yetki YazmaYetkisi => Yetki.TanimYonet;

    protected override List<Egitmen> TumKayitlar() =>
        Repo.Sorgula().OrderBy(e => e.Ad).ThenBy(e => e.Soyad).ToList();

    public List<Egitmen> AktifEgitmenler()
    {
        YetkiGerekli(OkumaYetkisi);
        return Repo.Sorgula().Where(e => e.Aktif).OrderBy(e => e.Ad).ToList();
    }

    protected override void OrtakKontrol(Egitmen egitmen)
    {
        if (Repo.VarMi(e => e.TcNo == egitmen.TcNo && e.Id != egitmen.Id))
            throw new IsKuraliException("Bu T.C. Kimlik No ile kayıtlı başka bir eğitmen var.");

        if (egitmen.IseBaslamaTarihi.Date > DateTime.Today)
            throw new IsKuraliException("İşe başlama tarihi bugünden ileri olamaz.");
    }

    protected override void SilmeOncesiKontrol(Egitmen egitmen)
    {
        bool dersiVar = Repo.Sorgula().Where(e => e.Id == egitmen.Id).Select(e => e.Dersler.Any()).First();
        if (dersiVar)
            throw new IsKuraliException(
                "Bu eğitmenin geçmiş veya planlanmış dersleri var, silinemez. Bunun yerine 'Pasif' yapabilirsiniz.");

        if (_kullaniciRepo.VarMi(k => k.EgitmenId == egitmen.Id))
            throw new IsKuraliException("Bu eğitmenin kullanıcı hesabı var. Önce hesabı silin.");
    }
}
