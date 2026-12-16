using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurucuKursu.Entities.Entities;

namespace SurucuKursu.DataAccess.Configurations;

/// <summary>Odemeler tablosunun ayarları (Fluent API).</summary>
public class OdemeConfiguration : IEntityTypeConfiguration<Odeme>
{
    /// <summary>Tablo adı, tutar alanı ve kursiyerle ilişki burada tanımlanır.</summary>
    public void Configure(EntityTypeBuilder<Odeme> builder)
    {
        builder.ToTable("Odemeler");

        builder.Property(o => o.Tutar).HasPrecision(18, 2);
        builder.Property(o => o.OdemeTipi).HasConversion<string>().HasMaxLength(20);
        builder.Property(o => o.Aciklama).HasMaxLength(200);

        builder.HasOne(o => o.Kursiyer).WithMany(k => k.Odemeler).HasForeignKey(o => o.KursiyerId);
    }
}
