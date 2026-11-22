using System.Security.Cryptography;

namespace SurucuKursu.Business.Security;

/// <summary>
/// Şifreleri düz metin olarak değil, PBKDF2 (SHA-256) ile tuzlanmış hash olarak saklar.
/// Saklanan biçim: "iterasyon.tuz.hash" (tuz ve hash Base64).
/// </summary>
internal static class SifreHasher
{
    private const int Iterasyon = 100_000;
    private const int TuzBoyutu = 16;
    private const int HashBoyutu = 32;

    public static string Hashle(string sifre)
    {
        byte[] tuz = RandomNumberGenerator.GetBytes(TuzBoyutu);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(sifre, tuz, Iterasyon, HashAlgorithmName.SHA256, HashBoyutu);

        return $"{Iterasyon}.{Convert.ToBase64String(tuz)}.{Convert.ToBase64String(hash)}";
    }

    public static bool Dogrula(string sifre, string kayitliHash)
    {
        string[] parcalar = kayitliHash.Split('.');
        if (parcalar.Length != 3 || !int.TryParse(parcalar[0], out int iterasyon))
            return false;

        byte[] tuz = Convert.FromBase64String(parcalar[1]);
        byte[] beklenen = Convert.FromBase64String(parcalar[2]);
        byte[] hesaplanan = Rfc2898DeriveBytes.Pbkdf2(sifre, tuz, iterasyon, HashAlgorithmName.SHA256, beklenen.Length);

        // Sabit sürede karşılaştırma: zamanlama saldırılarına karşı
        return CryptographicOperations.FixedTimeEquals(hesaplanan, beklenen);
    }
}
