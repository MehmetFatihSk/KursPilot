using System.Text;
using SurucuKursu.Business.Common;
using SurucuKursu.Entities.Entities;
using SurucuKursu.Entities.Enums;

namespace SurucuKursu.Business.YapayZeka;

/// <summary>
/// Kursiyerin ders performansları, eğitmen notları ve sınav sonuçlarından
/// yapay zekâ ile gelişim raporu üretir.
/// Gizlilik: modele ad, T.C. no, telefon gibi kişisel veriler GÖNDERİLMEZ; yalnızca anonim eğitim verisi gider.
/// </summary>
public class KursiyerDegerlendirici : AsistanBase
{
    private readonly Oturum _oturum;

    /// <summary>Değerlendirme, yapay zekâ servisi ve giriş yapan kullanıcının oturumu ile yapılır.</summary>
    public KursiyerDegerlendirici(IAiServisi ai, Oturum oturum) : base(ai)
    {
        _oturum = oturum;
    }

    protected override string SistemTalimati => """
        Sen bir sürücü kursunda eğitmenlere yardımcı olan bir değerlendirme asistanısın.
        Sana bir kursiyerin ANONİM ders ve sınav verileri verilecek.
        Bu verilere dayanarak Türkçe, kısa (en fazla 250 kelime) bir gelişim raporu yaz.

        Rapor şu başlıkları içersin:
        **Genel Durum** – 1-2 cümle.
        **Güçlü Yönler** – madde madde.
        **Gelişmesi Gereken Alanlar** – madde madde, eğitmen notlarındaki somut sorunlara atıf yap.
        **Öneriler** – somut ve uygulanabilir (ör. kaç ek ders, hangi manevra çalışılmalı).
        **Sınava Hazırlık** – "Hazır", "Neredeyse hazır" veya "Henüz hazır değil" + tek cümle gerekçe.

        Yalnızca verilen verilere dayan, veri uydurma. Veri yetersizse bunu açıkça belirt.
        Kursiyere doğrudan hitap etme; rapor eğitmen için yazılıyor.
        """;

    /// <param name="kursiyer">Dersleri, sınavları ve ehliyet sınıfı yüklenmiş kursiyer (KursiyerServisi.DetayliGetir).</param>
    public async Task<string> DegerlendirAsync(Kursiyer kursiyer, CancellationToken iptal = default)
    {
        // Eğitmen yalnızca kendisinin ders verdiği kursiyerleri değerlendirebilir
        if (_oturum.Rol == KullaniciRolu.Egitmen && !kursiyer.Dersler.Any(d => d.EgitmenId == _oturum.EgitmenId))
            throw new YetkisizIslemException("Yalnızca ders verdiğiniz kursiyerleri değerlendirebilirsiniz.");

        if (!kursiyer.Dersler.Any(d => d.Durum == DersDurumu.Tamamlandi))
            throw new YapayZekaException("Değerlendirme için kursiyerin en az bir tamamlanmış dersi olmalıdır.");

        var mesajlar = new[] { new SohbetMesaji(MesajRolu.Kullanici, VeriOzetiOlustur(kursiyer)) };
        return await Ai.YanitUretAsync(SistemTalimati, mesajlar, iptal);
    }

    /// <summary>Modele gönderilecek anonim veri özeti. (Raporda örnek olarak gösterilebilir.)</summary>
    public static string VeriOzetiOlustur(Kursiyer kursiyer)
    {
        var sb = new StringBuilder();
        EhliyetSinifi? sinif = kursiyer.EhliyetSinifi;

        sb.AppendLine("KURSİYER BİLGİLERİ (anonim)");
        sb.AppendLine($"- Yaş: {kursiyer.Yas}");
        sb.AppendLine($"- Ehliyet sınıfı: {sinif?.Kod} ({sinif?.Aciklama})");
        sb.AppendLine($"- Kurs durumu: {kursiyer.Durum}");
        sb.AppendLine($"- Tamamlanan direksiyon eğitimi: {kursiyer.TamamlananDireksiyonSaati:0.#} / {sinif?.GerekliDireksiyonSaati} saat");
        sb.AppendLine();

        sb.AppendLine("DİREKSİYON DERSLERİ (eskiden yeniye)");
        foreach (DireksiyonDersi ders in kursiyer.Dersler.OrderBy(d => d.BaslangicZamani))
        {
            string performans = ders.Performans is int p ? $"performans {p}/5" : "performans girilmedi";
            string not = string.IsNullOrWhiteSpace(ders.EgitmenNotu) ? "" : $" — Eğitmen notu: \"{ders.EgitmenNotu}\"";
            sb.AppendLine($"- {ders.BaslangicZamani:dd.MM.yyyy}, {ders.SureDakika} dk, {ders.Durum}, {performans}{not}");
        }
        sb.AppendLine();

        sb.AppendLine("SINAVLAR");
        if (kursiyer.Sinavlar.Count == 0)
            sb.AppendLine("- Henüz sınava girmedi.");

        foreach (Sinav sinav in kursiyer.Sinavlar.OrderBy(s => s.Tarih))
        {
            // Sınav türüne göre farklı ayrıntı (desen eşleme)
            string ayrinti = sinav switch
            {
                TeorikSinav t => $"puan {t.Puan} ({t.DogruSayisi}/{TeorikSinav.SoruSayisi} doğru)",
                DireksiyonSinavi d => string.IsNullOrWhiteSpace(d.HataNotlari) ? "görevli kararı" : $"hata notları: \"{d.HataNotlari}\"",
                _ => ""
            };
            sb.AppendLine($"- {sinav.SinavTuru}, {sinav.DenemeNo}. deneme, {sinav.Tarih:dd.MM.yyyy}: {sinav.SonucMetni}, {ayrinti}");
        }

        return sb.ToString();
    }
}
