using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurucuKursu.Entities.Entities;

namespace SurucuKursu.DataAccess.Configurations;

/// <summary>Kursiyerler tablosunun ayarları; kişi alanlarının ortak ayarları KisiConfiguration'dan gelir.</summary>
public class KursiyerConfiguration : KisiConfiguration<Kursiyer>
{
    /// <summary>Önce ortak kişi ayarları uygulanır, ardından kursiyere özel ayarlar yapılır.</summary>
    public override void Configure(EntityTypeBuilder<Kursiyer> builder)
    {
        base.Configure(builder);
        builder.ToTable("Kursiyerler");

        builder.Property(k => k.Durum).HasConversion<string>().HasMaxLength(20);

        builder.HasOne(k => k.EhliyetSinifi)
               .WithMany(s => s.Kursiyerler)
               .HasForeignKey(k => k.EhliyetSinifiId);
    }
}
