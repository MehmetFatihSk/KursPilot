using SurucuKursu.Business.Common;
using SurucuKursu.DataAccess.Repositories;
using SurucuKursu.Entities.Entities;

namespace SurucuKursu.Business.Services;

/// <summary>Eğitmen kayıtlarının iş kuralları: T.C. no benzersizliği ve silme koşulları.</summary>
public class EgitmenServisi : ServisBase<Egitmen>
{
    private readonly IRepository<Kullanici> _kullaniciRepo;

    /// <summary>Eğitmen işlemleri için gereken tablolar dışarıdan verilir.</summary>
    public EgitmenServisi(IRepository<Egitmen> repo, IRepository<Kullanici> kullaniciRepo, Oturum? oturum)
        : base(repo, oturum)
    {
        _kullaniciRepo = kullaniciRepo;
    }

    protected override string VarlikAdi => "Eğitmen";
    protected override Yetki OkumaYetkisi => Yetki.TanimGoruntule;
    protected override Yetki YazmaYetkisi => Yetki.TanimYonet;

    /// <summary>Eğitmenler ada göre sıralı listelenir.</summary>
    protected override List<Egitmen> TumKayitlar() =>
        Repo.Sorgula().OrderBy(e => e.Ad).ThenBy(e => e.Soyad).ToList();

    /// <summary>Yalnızca aktif eğitmenler listelenir (ders planlarken seçilebilenler).</summary>
    public List<Egitmen> AktifEgitmenler()
    {
        YetkiGerekli(OkumaYetkisi);
        return Repo.Sorgula().Where(e => e.Aktif).OrderBy(e => e.Ad).ToList();
    }

    /// <summary>Aynı T.C. Kimlik No ile ikinci eğitmen kaydedilemez.</summary>
    protected override void OrtakKontrol(Egitmen egitmen)
    {
        if (Repo.VarMi(e => e.TcNo == egitmen.TcNo && e.Id != egitmen.Id))
            throw new IsKuraliException("Bu T.C. Kimlik No ile kayıtlı başka bir eğitmen var.");

        if (egitmen.IseBaslamaTarihi.Date > DateTime.Today)
            throw new IsKuraliException("İşe başlama tarihi bugünden ileri olamaz.");
    }

    /// <summary>Dersi olan eğitmen silinemez; bunun yerine pasif yapılır.</summary>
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
