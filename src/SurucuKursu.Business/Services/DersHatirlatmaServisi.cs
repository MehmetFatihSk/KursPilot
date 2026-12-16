using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SurucuKursu.Business.Common;
using SurucuKursu.Business.Eposta;
using SurucuKursu.DataAccess.Repositories;
using SurucuKursu.Entities.Entities;
using SurucuKursu.Entities.Enums;

namespace SurucuKursu.Business.Services;

/// <summary>Bir hatırlatma turunun sonucu.</summary>
public sealed record HatirlatmaSonucu(int Gonderilen, int AdresiOlmayan, string? Hata);

/// <summary>
/// Dersinden yaklaşık bir gün önce kursiyere dersin tarihini, saatini, eğitmenini ve aracını hatırlatan e-posta gönderir.
///
/// Uygulamanın sürekli çalışan bir sunucusu olmadığı için gönderim, yönetici veya sekreter uygulamayı açık tuttuğu
/// sürece düzenli aralıklarla yapılır (bkz. AnaForm). Her turda önümüzdeki 24 saat içinde başlayacak ve henüz
/// hatırlatılmamış planlı dersler bulunur; e-posta gidince ders "hatırlatıldı" olarak işaretlenir, böylece aynı
/// derse ikinci kez e-posta gitmez. Dersin saati, süresi, eğitmeni veya aracı değişirse işaret kaldırılır
/// (DireksiyonDersiServisi) ve kursiyer yeni bilgilerle tekrar bilgilendirilir.
/// </summary>
public class DersHatirlatmaServisi
{
    /// <summary>Dersin başlamasına bu süreden az kaldığında hatırlatma gönderilir.</summary>
    public static readonly TimeSpan HatirlatmaSuresi = TimeSpan.FromHours(24);

    private static readonly CultureInfo Turkce = new("tr-TR");

    private readonly IRepository<DireksiyonDersi> _dersRepo;
    private readonly IRepository<Kullanici> _kullaniciRepo;
    private readonly IEpostaServisi _eposta;
    private readonly Oturum? _oturum;

    /// <summary>Hatırlatma için gereken tablolar ve e-posta servisi dışarıdan verilir.</summary>
    public DersHatirlatmaServisi(IRepository<DireksiyonDersi> dersRepo, IRepository<Kullanici> kullaniciRepo,
                                 IEpostaServisi eposta, Oturum? oturum)
    {
        _dersRepo = dersRepo;
        _kullaniciRepo = kullaniciRepo;
        _eposta = eposta;
        _oturum = oturum;
    }

    /// <summary>
    /// Önümüzdeki 24 saat içindeki, henüz hatırlatılmamış planlı derslerin kursiyerlerine e-posta gönderir.
    /// E-postası olmayan kursiyerler atlanır. Gönderim bir hata verirse tur durur; kalan dersler sonraki turda denenir.
    /// </summary>
    public HatirlatmaSonucu YaklasanDersleriHatirlat(DateTime simdi)
    {
        (_oturum ?? throw new YetkisizIslemException()).YetkiGerekli(Yetki.DersPlanla);

        List<DireksiyonDersi> dersler = _dersRepo.Sorgula()
            .Include(d => d.Kursiyer).Include(d => d.Egitmen).Include(d => d.Arac)
            .Where(d => d.Durum == DersDurumu.Planlandi && d.HatirlatilanZaman == null
                        && d.BaslangicZamani > simdi && d.BaslangicZamani <= simdi + HatirlatmaSuresi)
            .OrderBy(d => d.BaslangicZamani)
            .ToList();

        int gonderilen = 0, adresiOlmayan = 0;
        foreach (DireksiyonDersi ders in dersler)
        {
            string? adres = ders.Kursiyer is null ? null : KursiyerAdresi.Bul(ders.Kursiyer, _kullaniciRepo);
            if (adres is null)
            {
                adresiOlmayan++;
                continue;
            }

            try
            {
                _eposta.Gonder(EpostaSablonu.Mesaj(adres, "KursPilot – Direksiyon dersiniz yaklaşıyor", HatirlatmaIcerigi(ders, simdi)));
            }
            catch (EpostaException ex)
            {
                _dersRepo.Kaydet();   // o ana kadar gönderilenlerin işaretleri kaybolmasın
                return new HatirlatmaSonucu(gonderilen, adresiOlmayan, ex.Message);
            }

            ders.HatirlatilanZaman = simdi;
            gonderilen++;
        }

        _dersRepo.Kaydet();
        return new HatirlatmaSonucu(gonderilen, adresiOlmayan, null);
    }

    /// <summary>E-postanın içeriği: ne zaman (yarın / bugün), saat aralığı, eğitmen ve araç.</summary>
    private static EpostaIcerigi HatirlatmaIcerigi(DireksiyonDersi ders, DateTime simdi)
    {
        string gun = ders.BaslangicZamani.Date == simdi.Date ? "bugün"
                   : ders.BaslangicZamani.Date == simdi.Date.AddDays(1) ? "yarın"
                   : ders.BaslangicZamani.ToString("dd MMMM", Turkce);
        Arac? arac = ders.Arac;

        return new EpostaIcerigi(
            Baslik: "Direksiyon dersiniz yaklaşıyor",
            Selam: $"Merhaba {ders.Kursiyer?.Ad},",
            Paragraflar: new[]
            {
                $"Direksiyon dersiniz {gun}, saat {ders.BaslangicZamani:HH:mm}. Ders bilgileri aşağıdadır.",
                "Lütfen ehliyet eğitimi için yanınızda kimliğinizi bulundurun ve dersten birkaç dakika önce hazır olun."
            })
        {
            Bilgiler = new[]
            {
                new EpostaBilgisi("Tarih", ders.BaslangicZamani.ToString("dd MMMM yyyy, dddd", Turkce)),
                new EpostaBilgisi("Saat", $"{ders.BaslangicZamani:HH:mm} - {ders.BitisZamani:HH:mm}", Vurgulu: true),
                new EpostaBilgisi("Eğitmen", ders.Egitmen?.AdSoyad ?? "-"),
                new EpostaBilgisi("Araç", arac is null ? "-" : $"{arac.Plaka} ({arac.Marka} {arac.Model})")
            },
            Not = "Derse gelemeyecekseniz lütfen kurs ofisine önceden haber verin. " +
                  "Ders saatiniz değişirse size yeni bilgilerle tekrar e-posta gönderilir."
        };
    }
}
