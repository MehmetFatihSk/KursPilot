using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurucuKursu.Entities.Entities;

namespace SurucuKursu.DataAccess.Configurations;

/// <summary>Araclar tablosunun ayarları (Fluent API).</summary>
public class AracConfiguration : IEntityTypeConfiguration<Arac>
{
    /// <summary>Tablo adı, alan uzunlukları, ilişkiler ve indeksler burada tanımlanır.</summary>
    public void Configure(EntityTypeBuilder<Arac> builder)
    {
        builder.ToTable("Araclar");

        builder.Property(a => a.Plaka).HasMaxLength(15).IsRequired();
        builder.HasIndex(a => a.Plaka).IsUnique();
        builder.Property(a => a.Marka).HasMaxLength(30).IsRequired();
        builder.Property(a => a.Model).HasMaxLength(30).IsRequired();
        builder.Property(a => a.VitesTipi).HasConversion<string>().HasMaxLength(20);

        builder.HasOne(a => a.EhliyetSinifi)
               .WithMany(s => s.Araclar)
               .HasForeignKey(a => a.EhliyetSinifiId);
    }
}
