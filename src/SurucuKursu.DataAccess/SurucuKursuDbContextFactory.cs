using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SurucuKursu.DataAccess;

/// <summary>
/// DbContext üretir. Hem uygulama çalışırken hem de migration komutları
/// (dotnet ef) çalıştırılırken bu sınıf kullanılır.
/// </summary>
public class SurucuKursuDbContextFactory : IDesignTimeDbContextFactory<SurucuKursuDbContext>
{
    public SurucuKursuDbContext CreateDbContext(string[] args) => Olustur();

    public static SurucuKursuDbContext Olustur()
    {
        var options = new DbContextOptionsBuilder<SurucuKursuDbContext>()
            .UseSqlite(BaglantiAyarlari.BaglantiDizesi())
            .Options;

        return new SurucuKursuDbContext(options);
    }
}
