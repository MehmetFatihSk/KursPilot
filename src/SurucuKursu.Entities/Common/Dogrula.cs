namespace SurucuKursu.Entities.Common;

/// <summary>
/// Property'lerde tekrar tekrar kullanılan doğrulama kuralları.
/// Her metot geçerli değeri (gerekirse düzeltilmiş hâliyle) döndürür,
/// geçersizse DogrulamaException fırlatır.
/// </summary>
internal static class Dogrula
{
    /// <summary>Boş bırakılamayan metni kontrol eder: boşluklar atılır, uzunluk sınırı aşılamaz.</summary>
    public static string ZorunluMetin(string? deger, string alanAdi, int maxUzunluk)
    {
        if (string.IsNullOrWhiteSpace(deger))
            throw new DogrulamaException(alanAdi, $"{alanAdi} boş bırakılamaz.");

        deger = deger.Trim();
        if (deger.Length > maxUzunluk)
            throw new DogrulamaException(alanAdi, $"{alanAdi} en fazla {maxUzunluk} karakter olabilir.");

        return deger;
    }

    /// <summary>Boş bırakılabilen metni kontrol eder; boşsa null olarak saklanır.</summary>
    public static string? OpsiyonelMetin(string? deger, string alanAdi, int maxUzunluk)
    {
        if (string.IsNullOrWhiteSpace(deger))
            return null;

        return ZorunluMetin(deger, alanAdi, maxUzunluk);
    }

    /// <summary>
    /// T.C. kimlik numarasını resmi algoritmaya göre doğrular:
    /// 11 hane, ilk hane 0 olamaz, 10. ve 11. haneler kontrol hanesidir.
    /// </summary>
    public static string TcKimlikNo(string? deger)
    {
        const string alan = "T.C. Kimlik No";
        deger = deger?.Trim();

        if (deger is null || deger.Length != 11 || !deger.All(char.IsDigit) || deger[0] == '0')
            throw new DogrulamaException(alan, "T.C. Kimlik No 11 haneli olmalı ve 0 ile başlamamalıdır.");

        int[] h = deger.Select(c => c - '0').ToArray();
        int tekler = h[0] + h[2] + h[4] + h[6] + h[8];
        int ciftler = h[1] + h[3] + h[5] + h[7];
        int onuncu = ((tekler * 7 - ciftler) % 10 + 10) % 10;
        int onbirinci = h.Take(10).Sum() % 10;

        if (h[9] != onuncu || h[10] != onbirinci)
            throw new DogrulamaException(alan, "Geçersiz T.C. Kimlik No.");

        return deger;
    }

    /// <summary>Telefondan rakam dışı karakterler atılır; numara 05 ile başlayan 11 haneli biçimde saklanır.</summary>
    public static string Telefon(string? deger)
    {
        const string alan = "Telefon";
        string rakamlar = new((deger ?? "").Where(char.IsDigit).ToArray());

        // 05xx... (11 hane) veya 5xx... (10 hane) kabul edilir, 0'lı biçimde saklanır.
        if (rakamlar.Length == 10 && rakamlar[0] == '5')
            rakamlar = "0" + rakamlar;

        if (rakamlar.Length != 11 || !rakamlar.StartsWith("05"))
            throw new DogrulamaException(alan, "Telefon numarası 05XX XXX XX XX biçiminde olmalıdır.");

        return rakamlar;
    }

    /// <summary>E-posta adresinin biçimini kontrol eder; boş bırakılabilir.</summary>
    public static string? Email(string? deger)
    {
        if (string.IsNullOrWhiteSpace(deger))
            return null;

        deger = deger.Trim();
        int at = deger.IndexOf('@');
        if (at <= 0 || at != deger.LastIndexOf('@') || !deger[(at + 1)..].Contains('.'))
            throw new DogrulamaException("E-posta", "Geçerli bir e-posta adresi giriniz.");

        return deger;
    }

    /// <summary>Tutarın sıfırdan büyük olduğunu kontrol eder.</summary>
    public static decimal PozitifTutar(decimal deger, string alanAdi)
    {
        if (deger <= 0)
            throw new DogrulamaException(alanAdi, $"{alanAdi} sıfırdan büyük olmalıdır.");

        return deger;
    }

    /// <summary>Sayının verilen alt ve üst sınır arasında olduğunu kontrol eder.</summary>
    public static int Aralik(int deger, int min, int max, string alanAdi)
    {
        if (deger < min || deger > max)
            throw new DogrulamaException(alanAdi, $"{alanAdi} {min} ile {max} arasında olmalıdır.");

        return deger;
    }
}
