using Microsoft.EntityFrameworkCore;
using SurucuKursu.Entities.Entities;

namespace SurucuKursu.DataAccess;

/// <summary>Uygulamanın veritabanı bağlantısı; her DbSet bir tabloyu temsil eder.</summary>
public class SurucuKursuDbContext : DbContext
{
    /// <summary>Bağlantı ayarları (SQLite dosya yolu) dışarıdan verilir.</summary>
    public SurucuKursuDbContext(DbContextOptions<SurucuKursuDbContext> options) : base(options)
    {
    }

    public DbSet<EhliyetSinifi> EhliyetSiniflari => Set<EhliyetSinifi>();
    public DbSet<Kursiyer> Kursiyerler => Set<Kursiyer>();
    public DbSet<Egitmen> Egitmenler => Set<Egitmen>();
    public DbSet<Arac> Araclar => Set<Arac>();
    public DbSet<DireksiyonDersi> DireksiyonDersleri => Set<DireksiyonDersi>();
    public DbSet<Sinav> Sinavlar => Set<Sinav>();
    public DbSet<Odeme> Odemeler => Set<Odeme>();
    public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();
    public DbSet<DogrulamaKodu> DogrulamaKodlari => Set<DogrulamaKodu>();

    /// <summary>Tablo ayarları Configurations klasöründeki sınıflardan okunarak uygulanır.</summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Configurations klasöründeki tüm IEntityTypeConfiguration sınıflarını uygular
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SurucuKursuDbContext).Assembly);

        // Hiçbir ilişkide zincirleme silme (cascade) yok:
        // dersi, sınavı veya ödemesi olan bir kayıt yanlışlıkla silinemez;
        // kursiyer silmek yerine durumu "Ayrildi" yapılır.
        // (Ayrıca EhliyetSinifi-Kursiyer-Ders ve EhliyetSinifi-Arac-Ders gibi
        //  çoklu silme yolları, SQL Server gibi veritabanlarında hata verirdi.)
        foreach (var iliski in modelBuilder.Model.GetEntityTypes().SelectMany(t => t.GetForeignKeys()))
        {
            iliski.DeleteBehavior = DeleteBehavior.Restrict;
        }
    }
}
