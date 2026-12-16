using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurucuKursu.Entities.Entities;

namespace SurucuKursu.DataAccess.Configurations;

/// <summary>DogrulamaKodlari tablosunun ayarları (Fluent API).</summary>
public class DogrulamaKoduConfiguration : IEntityTypeConfiguration<DogrulamaKodu>
{
    /// <summary>Tablo adı, kodun hash alanı, kodun amacı ve kullanıcıyla ilişki burada tanımlanır.</summary>
    public void Configure(EntityTypeBuilder<DogrulamaKodu> builder)
    {
        builder.ToTable("DogrulamaKodlari");

        builder.Property(d => d.KodHash).HasMaxLength(200).IsRequired();
        builder.Property(d => d.Amac).HasConversion<string>().HasMaxLength(30);

        builder.HasOne(d => d.Kullanici).WithMany().HasForeignKey(d => d.KullaniciId);
        builder.HasIndex(d => new { d.KullaniciId, d.Kullanildi });
    }
}
