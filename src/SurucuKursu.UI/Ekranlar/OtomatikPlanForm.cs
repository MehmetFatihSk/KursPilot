using System.Globalization;
using SurucuKursu.Business;
using SurucuKursu.Business.Common;
using SurucuKursu.Business.Planlama;
using SurucuKursu.UI.Ortak;

namespace SurucuKursu.UI.Ekranlar;

/// <summary>
/// Otomatik planlamanın önizlemesi: önerilen dersler işaretli olarak listelenir, istenmeyenlerin işareti
/// kaldırılır ve "Seçilenleri Kaydet" ile yalnızca işaretli dersler kaydedilir.
/// Yerleştirilemeyen kursiyerler nedenleriyle birlikte listenin üstünde yazılır.
/// </summary>
public class OtomatikPlanForm : DiyalogFormu
{
    private const int GosterilecekUyari = 5;
    private static readonly CultureInfo Turkce = new("tr-TR");

    private readonly Oturum _oturum;
    private readonly DataGridView _liste;

    /// <summary>Önerilen dersler işaretli olarak listelenir; yerleştirilemeyen kursiyerler üstte yazılır.</summary>
    public OtomatikPlanForm(Oturum oturum, PlanlamaSonucu plan, string haftaMetni)
        : base("Haftayı otomatik planla", "Seçilenleri Kaydet", sutunSayisi: 3, simge: Tema.Simgeler.Takvim)
    {
        _oturum = oturum;
        AltBaslikYaz($"{haftaMetni} haftası için {plan.Oneriler.Count} ders önerildi. " +
                     "Kaydetmek istemediğiniz derslerin işaretini kaldırın. Kaydedilen dersler takvimden ayrıca düzenlenebilir.");

        if (plan.Uyarilar.Count > 0)
            AciklamaEkle(UyariMetni(plan.Uyarilar));

        _liste = OneriListesi(plan.Oneriler);
        AlanEkle("Önerilen dersler", _liste, yukseklik: 380, tumSatir: true);
    }

    /// <summary>Kaydetme sonucu (kaç ders kaydedildi, hangileri atlandı); form OK ile kapanınca dolu olur.</summary>
    public OneriKayitSonucu? Sonuc { get; private set; }

    /// <summary>Yalnızca işaretli öneriler ders olarak kaydedilir.</summary>
    protected override void Kaydet()
    {
        List<DersOnerisi> secilenler = _liste.Rows.Cast<DataGridViewRow>()
            .Where(r => r.Cells[0].Value is true)
            .Select(r => (DersOnerisi)r.Tag!)
            .ToList();
        if (secilenler.Count == 0)
            throw new IsKuraliException("Kaydedilecek en az bir ders seçin.");

        using var servisler = new Servisler(_oturum);
        Sonuc = servisler.Ders.OnerileriKaydet(secilenler);
    }

    /// <summary>İlk sütunu onay kutusu olan, diğer sütunları salt okunur öneri listesi.</summary>
    private static DataGridView OneriListesi(IReadOnlyList<DersOnerisi> oneriler)
    {
        var liste = new DataGridView
        {
            AllowUserToAddRows = false,
            AllowUserToResizeRows = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        Tema.Tablo(liste);

        // Onay kutusu düz (flat) çizilir; tablonun geri kalanıyla aynı sade görünümde olur
        var secim = new DataGridViewCheckBoxColumn { HeaderText = "", FillWeight = 14, FlatStyle = FlatStyle.Flat };
        secim.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        secim.DefaultCellStyle.Padding = Padding.Empty;
        liste.Columns.Add(secim);
        foreach (string baslik in new[] { "Gün", "Saat", "Kursiyer", "Eğitmen", "Araç" })
            liste.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = baslik, ReadOnly = true });
        liste.Columns[1].FillWeight = 70;
        liste.Columns[2].FillWeight = 55;
        liste.Columns[5].FillWeight = 120;

        foreach (DersOnerisi o in oneriler)
        {
            int sira = liste.Rows.Add(true, o.Baslangic.ToString("dddd dd.MM", Turkce),
                                      $"{o.Baslangic:HH:mm} - {o.Bitis:HH:mm}", o.Kursiyer, o.Egitmen, o.Arac);
            liste.Rows[sira].Tag = o;
        }
        // Onay kutusu tek tıklamayla değişsin diye düzenleme hemen başlar
        liste.EditMode = DataGridViewEditMode.EditOnEnter;
        return liste;
    }

    /// <summary>Yerleştirilemeyen kursiyerlerin ilk birkaçı yazılır; fazlası sayı olarak belirtilir.</summary>
    private static string UyariMetni(IReadOnlyList<string> uyarilar)
    {
        IEnumerable<string> satirlar = uyarilar.Take(GosterilecekUyari);
        string metin = "Planlanamayanlar:\n" + string.Join("\n", satirlar);
        return uyarilar.Count > GosterilecekUyari
            ? metin + $"\nve {uyarilar.Count - GosterilecekUyari} kursiyer daha."
            : metin;
    }
}
