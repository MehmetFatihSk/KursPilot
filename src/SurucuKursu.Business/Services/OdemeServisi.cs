using Microsoft.EntityFrameworkCore;
using SurucuKursu.Business.Common;
using SurucuKursu.Business.Eposta;
using SurucuKursu.DataAccess.Repositories;
using SurucuKursu.Entities.Entities;
using SurucuKursu.Entities.Enums;

namespace SurucuKursu.Business.Services;

/// <summary>
/// Ödemeler. Kursiyer kurs ofisinde POS cihazı veya nakitle öder; yönetici/sekreter tutarı uygulamaya
/// girer (uygulama kart bilgisi almaz). Kayıttan sonra kursiyere ödeme için teşekkür eden ve kalan
/// borcunu bildiren bir e-posta gönderilir. Kursiyer kendi ödemelerini kendi ekranından görür.
/// </summary>
public class OdemeServisi : ServisBase<Odeme>
{
    private readonly IRepository<Kursiyer> _kursiyerRepo;
    private readonly IRepository<Kullanici> _kullaniciRepo;
    private readonly IEpostaServisi _eposta;

    public OdemeServisi(IRepository<Odeme> repo, IRepository<Kursiyer> kursiyerRepo, IRepository<Kullanici> kullaniciRepo,
                        IEpostaServisi eposta, Oturum? oturum)
        : base(repo, oturum)
    {
        _kursiyerRepo = kursiyerRepo;
        _kullaniciRepo = kullaniciRepo;
        _eposta = eposta;
    }

    /// <summary>
    /// Son eklenen ödemenin bilgilendirme e-postası ne oldu? (Arayüz kullanıcıya gösterir.)
    /// E-posta gönderilemese de ödeme kaydı geçerlidir; ödeme e-posta yüzünden geri alınmaz.
    /// </summary>
    public string? SonBilgilendirme { get; private set; }

    protected override string VarlikAdi => "Ödeme";
    protected override Yetki OkumaYetkisi => Yetki.OdemeGoruntule;
    protected override Yetki YazmaYetkisi => Yetki.OdemeAl;

    protected override List<Odeme> TumKayitlar() =>
        Repo.Sorgula().Include(o => o.Kursiyer).OrderByDescending(o => o.Tarih).ThenByDescending(o => o.Id).ToList();

    public List<Odeme> KursiyerinOdemeleri(int kursiyerId)
    {
        YetkiGerekli(OkumaYetkisi);
        return Repo.Sorgula().Where(o => o.KursiyerId == kursiyerId).OrderBy(o => o.Tarih).ToList();
    }

    /// <summary>Belirli tarih aralığında alınan toplam ödeme (dashboard / rapor için).</summary>
    public decimal ToplamTahsilat(DateTime baslangic, DateTime bitis)
    {
        YetkiGerekli(Yetki.RaporGoruntule);
        return Repo.Sorgula()
            .Where(o => o.Tarih >= baslangic && o.Tarih < bitis)
            .Select(o => o.Tutar)
            .ToList()   // SQLite decimal toplamını SQL'de yapamaz; toplama C# tarafında
            .Sum();
    }

    // ---------- Kursiyerin kendi ödemeleri (kursiyer hesabıyla giriş yapınca) ----------

    /// <summary>Giriş yapan kursiyerin kendi ödemeleri (en yeni üstte).</summary>
    public List<Odeme> KendiOdemelerim()
    {
        int kursiyerId = KendiKursiyerId();   // sorgudan önce: kursiyer değilse anlaşılır yetki hatası
        return Repo.Sorgula().Where(o => o.KursiyerId == kursiyerId)
                   .OrderByDescending(o => o.Tarih).ThenByDescending(o => o.Id).ToList();
    }

    // ---------- Ödeme sonrası bilgilendirme ----------

    /// <summary>Yeni ödeme kaydedildikten sonra kursiyere teşekkür ve kalan borç e-postası (Template Method adımı).</summary>
    protected override void EklemeSonrasi(Odeme odeme)
    {
        Kursiyer kursiyer = _kursiyerRepo.Sorgula()
            .Include(k => k.EhliyetSinifi)
            .Include(k => k.Odemeler)
            .First(k => k.Id == odeme.KursiyerId);

        string? adres = BilgilendirmeAdresi(kursiyer);
        if (adres is null)
        {
            SonBilgilendirme = "Kursiyerin kayıtlı e-posta adresi olmadığı için bilgilendirme e-postası gönderilmedi.";
            return;
        }

        decimal ucret = kursiyer.EhliyetSinifi?.Ucret ?? 0;
        decimal odenen = kursiyer.Odemeler.Sum(o => o.Tutar);
        decimal kalan = Math.Max(0, ucret - odenen);
        string kalanSatiri = kalan > 0
            ? $"Kalan borcunuz    : {kalan:N2} TL"
            : "Kurs ücretinin tamamını ödediniz. Teşekkür ederiz!";

        var mesaj = new EpostaMesaji(adres, "KursPilot – Ödemeniz alındı",
            $"Merhaba {kursiyer.Ad},\r\n\r\n" +
            $"{odeme.Tarih:dd.MM.yyyy} tarihli {odeme.Tutar:N2} TL tutarındaki ödemeniz alınmıştır. " +
            "Ödemeniz için teşekkür ederiz.\r\n\r\n" +
            $"Ödeme tipi        : {OdemeTipiMetni(odeme.OdemeTipi)}\r\n" +
            $"Kurs ücreti       : {ucret:N2} TL\r\n" +
            $"Toplam ödenen     : {odenen:N2} TL\r\n" +
            $"{kalanSatiri}\r\n\r\n" +
            "Ödeme geçmişinizi uygulamada \"Ödemelerim\" ekranından görebilirsiniz.\r\n\r\n" +
            "KursPilot Sürücü Kursu");

        try
        {
            _eposta.Gonder(mesaj);
            SonBilgilendirme = $"Bilgilendirme e-postası gönderildi: {adres}" +
                               (_eposta.GercekGonderim ? "" : " (test modu: Postalar klasörüne yazıldı)");
        }
        catch (EpostaException ex)
        {
            // Ödeme kaydedildi; e-posta sorunu ödemeyi geçersiz kılmaz
            SonBilgilendirme = "Ödeme kaydedildi ancak bilgilendirme e-postası gönderilemedi: " + ex.Message;
        }
    }

    /// <summary>Önce kursiyerin doğrulanmış hesap e-postası, yoksa kursiyer kaydındaki e-posta.</summary>
    private string? BilgilendirmeAdresi(Kursiyer kursiyer)
    {
        Kullanici? hesap = _kullaniciRepo.Sorgula().FirstOrDefault(k => k.KursiyerId == kursiyer.Id);
        if (hesap is { EmailDogrulandi: true, Email: not null })
            return hesap.Email;
        return kursiyer.Email ?? hesap?.Email;
    }

    private static string OdemeTipiMetni(OdemeTipi tip) => tip switch
    {
        OdemeTipi.KrediKarti => "Kredi kartı (POS)",
        OdemeTipi.Havale => "Havale / EFT",
        _ => "Nakit"
    };

    /// <summary>Oturum bir kursiyer hesabı değilse bu işlemler yapılamaz.</summary>
    private int KendiKursiyerId() =>
        Oturum?.KursiyerId ?? throw new YetkisizIslemException("Bu işlem yalnızca kursiyer hesapları içindir.");

    protected override void OrtakKontrol(Odeme odeme)
    {
        if (odeme.Tarih.Date > DateTime.Today)
            throw new IsKuraliException("Ödeme tarihi bugünden ileri olamaz.");

        Kursiyer kursiyer = _kursiyerRepo.Sorgula()
            .Include(k => k.EhliyetSinifi)
            .Include(k => k.Odemeler)
            .FirstOrDefault(k => k.Id == odeme.KursiyerId)
            ?? throw new IsKuraliException("Lütfen bir kursiyer seçin.");

        // Güncellemede ödemenin kendisi hesaba katılmaz
        decimal digerOdemeler = kursiyer.Odemeler.Where(o => o.Id != odeme.Id).Sum(o => o.Tutar);
        decimal kalan = kursiyer.EhliyetSinifi!.Ucret - digerOdemeler;

        if (kalan <= 0)
            throw new IsKuraliException($"{kursiyer.AdSoyad} kurs ücretinin tamamını ödemiş.");
        if (odeme.Tutar > kalan)
            throw new IsKuraliException($"Ödeme tutarı kalan borcu aşamaz. Kalan borç: {kalan:N2} TL.");
    }
}
