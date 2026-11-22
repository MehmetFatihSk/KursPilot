using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurucuKursu.Entities.Entities;

namespace SurucuKursu.DataAccess.Configurations;

/// <summary>
/// Sınav hiyerarşisi tek tabloda tutulur (Table-Per-Hierarchy).
/// "Tur" sütunu satırın TeorikSinav mı DireksiyonSinavi mı olduğunu belirtir.
/// Yalnızca bir alt türe ait sütunlar (DogruSayisi, AracId...) diğer tür için NULL olur.
/// </summary>
public class SinavConfiguration : IEntityTypeConfiguration<Sinav>
{
    public void Configure(EntityTypeBuilder<Sinav> builder)
    {
        builder.ToTable("Sinavlar");

        builder.HasDiscriminator<string>("Tur")
               .HasValue<TeorikSinav>("Teorik")
               .HasValue<DireksiyonSinavi>("Direksiyon");

        builder.Property("Tur").HasMaxLength(20);

        builder.HasOne(s => s.Kursiyer).WithMany(k => k.Sinavlar).HasForeignKey(s => s.KursiyerId);
    }
}

public class DireksiyonSinaviConfiguration : IEntityTypeConfiguration<DireksiyonSinavi>
{
    public void Configure(EntityTypeBuilder<DireksiyonSinavi> builder)
    {
        builder.Property(s => s.HataNotlari).HasMaxLength(500);

        builder.HasOne(s => s.Arac).WithMany().HasForeignKey(s => s.AracId);
    }
}
