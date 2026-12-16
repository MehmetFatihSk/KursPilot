using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SurucuKursu.Business.Common;
using SurucuKursu.DataAccess.Repositories;
using SurucuKursu.Entities.Entities;
using SurucuKursu.Entities.Enums;

namespace SurucuKursu.Business.Services;

/// <summary>Kursiyer kayıtlarının iş kuralları: T.C. no benzersizliği, yaş kontrolü, arama ve silme koşulları.</summary>
public class KursiyerServisi : ServisBase<Kursiyer>
{
    /// <summary>Ehliyet sınıfına göre ehliyet alma yaşı.</summary>
    private static readonly Dictionary<string, int> EhliyetYaslari = new()
    {
        ["A2"] = 18,
        ["B"] = 18,
        ["C"] = 21
    };

    private static readonly CompareInfo Turkce = new CultureInfo("tr-TR").CompareInfo;

    private readonly IRepository<EhliyetSinifi> _sinifRepo;
    private readonly IRepository<Kullanici> _kullaniciRepo;

    /// <summary>Kursiyer işlemleri için gereken tablolar dışarıdan verilir.</summary>
    public KursiyerServisi(IRepository<Kursiyer> repo, IRepository<EhliyetSinifi> sinifRepo,
                           IRepository<Kullanici> kullaniciRepo, Oturum? oturum)
        : base(repo, oturum)
    {
        _sinifRepo = sinifRepo;
        _kullaniciRepo = kullaniciRepo;
    }

    protected override string VarlikAdi => "Kursiyer";
    protected override Yetki OkumaYetkisi => Yetki.KursiyerGoruntule;
    protected override Yetki YazmaYetkisi => Yetki.KursiyerYonet;

    /// <summary>Liste ekranı için kayıtlar; kalan borç ve direksiyon saati hesabı için sınıf, ödeme ve ders bilgileri de yüklenir.</summary>
    protected override List<Kursiyer> TumKayitlar() =>
        Repo.Sorgula()
            .Include(k => k.EhliyetSinifi)
            .Include(k => k.Odemeler)
            .Include(k => k.Dersler)
            .AsSplitQuery()
            .OrderBy(k => k.Ad).ThenBy(k => k.Soyad)
            .ToList();

    /// <summary>
    /// Ad, soyad, T.C. no veya telefona göre büyük/küçük harf duyarsız arama.
    /// Türkçe karakterleri (İ/i, Ş/ş...) doğru eşleştirmek için filtreleme C# tarafında yapılır;
    /// bir kursun kursiyer sayısı için bu yeterince hızlıdır.
    /// </summary>
    public List<Kursiyer> Ara(string metin)
    {
        YetkiGerekli(OkumaYetkisi);
        if (string.IsNullOrWhiteSpace(metin))
            return TumKayitlar();

        metin = metin.Trim();
        return TumKayitlar()
            .Where(k => IcerirMi(k.Ad, metin) || IcerirMi(k.Soyad, metin) ||
                        k.TcNo.Contains(metin) || k.Telefon.Contains(metin))
            .ToList();
    }

    /// <summary>Kursiyerin tüm geçmişi (dersler + eğitmenleri, sınavlar, ödemeler). AI değerlendirmesi de bunu kullanır.</summary>
    public Kursiyer DetayliGetir(int id)
    {
        YetkiGerekli(OkumaYetkisi);
        return DetayliYukle(id);
    }

    /// <summary>Kursiyer hesabıyla giriş yapan kişinin yalnızca kendi bilgileri.</summary>
    public Kursiyer KendiBilgilerim()
    {
        if (Oturum?.KursiyerId is not int kursiyerId)
            throw new YetkisizIslemException("Bu ekran yalnızca kursiyer hesapları içindir.");

        return DetayliYukle(kursiyerId);
    }

    /// <summary>Kaydı silmek yerine kursiyeri "Ayrıldı" durumuna alır (geçmiş korunur).</summary>
    public void AyrildiOlarakIsaretle(int id)
    {
        YetkiGerekli(YazmaYetkisi);
        Kursiyer kursiyer = KayitGetir(id);
        if (kursiyer.Durum == KursiyerDurumu.Mezun)
            throw new IsKuraliException("Mezun olmuş bir kursiyer 'Ayrıldı' olarak işaretlenemez.");

        kursiyer.Durum = KursiyerDurumu.Ayrildi;
        Kaydet();
    }

    /// <summary>Aynı T.C. no ile ikinci kursiyer kaydedilemez ve kursiyerin yaşı ehliyet sınıfına uygun olmalıdır.</summary>
    protected override void OrtakKontrol(Kursiyer kursiyer)
    {
        if (Repo.VarMi(k => k.TcNo == kursiyer.TcNo && k.Id != kursiyer.Id))
            throw new IsKuraliException("Bu T.C. Kimlik No ile kayıtlı başka bir kursiyer var.");

        EhliyetSinifi sinif = _sinifRepo.GetirId(kursiyer.EhliyetSinifiId)
            ?? throw new IsKuraliException("Lütfen geçerli bir ehliyet sınıfı seçin.");

        if (kursiyer.KayitTarihi.Date > DateTime.Today)
            throw new IsKuraliException("Kayıt tarihi bugünden ileri olamaz.");

        // Kursa, ehliyet yaşını doldurmadan en fazla 1 yıl önce kayıt olunabilir;
        // sınava kadar yaş tamamlanmış olur.
        if (EhliyetYaslari.TryGetValue(sinif.Kod, out int ehliyetYasi) && kursiyer.Yas < ehliyetYasi - 1)
            throw new IsKuraliException(
                $"{sinif.Kod} sınıfı için kursiyer en az {ehliyetYasi - 1} yaşında olmalıdır (şu an {kursiyer.Yas}).");
    }

    /// <summary>Dersi, sınavı veya ödemesi olan kursiyer silinemez; bunun yerine "Ayrıldı" yapılır.</summary>
    protected override void SilmeOncesiKontrol(Kursiyer kursiyer)
    {
        bool gecmisiVar = Repo.Sorgula()
            .Where(k => k.Id == kursiyer.Id)
            .Select(k => k.Dersler.Any() || k.Sinavlar.Any() || k.Odemeler.Any())
            .First();

        if (gecmisiVar)
            throw new IsKuraliException(
                "Bu kursiyerin ders, sınav veya ödeme kaydı var, silinemez. Bunun yerine 'Ayrıldı' olarak işaretleyin.");

        if (_kullaniciRepo.VarMi(k => k.KursiyerId == kursiyer.Id))
            throw new IsKuraliException("Bu kursiyerin kullanıcı hesabı var. Önce hesabı silin.");
    }

    /// <summary>Kursiyer; ehliyet sınıfı, dersleri, sınavları ve ödemeleriyle birlikte yüklenir.</summary>
    private Kursiyer DetayliYukle(int id) =>
        Repo.Sorgula()
            .Include(k => k.EhliyetSinifi)
            .Include(k => k.Dersler).ThenInclude(d => d.Egitmen)
            .Include(k => k.Dersler).ThenInclude(d => d.Arac)
            .Include(k => k.Sinavlar)
            .Include(k => k.Odemeler)
            .AsSplitQuery()
            .FirstOrDefault(k => k.Id == id)
        ?? throw new IsKuraliException($"Kursiyer bulunamadı (Id: {id}).");

    /// <summary>Türkçe harflere uygun, büyük/küçük harf duyarsız arama yapılır.</summary>
    private static bool IcerirMi(string kaynak, string aranan) =>
        Turkce.IndexOf(kaynak, aranan, CompareOptions.IgnoreCase) >= 0;
}
