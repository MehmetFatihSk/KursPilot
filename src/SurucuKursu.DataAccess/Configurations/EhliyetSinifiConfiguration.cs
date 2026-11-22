using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurucuKursu.Entities.Entities;

namespace SurucuKursu.DataAccess.Configurations;

public class EhliyetSinifiConfiguration : IEntityTypeConfiguration<EhliyetSinifi>
{
    public void Configure(EntityTypeBuilder<EhliyetSinifi> builder)
    {
        builder.ToTable("EhliyetSiniflari");

        builder.Property(s => s.Kod).HasMaxLength(5).IsRequired();
        builder.HasIndex(s => s.Kod).IsUnique();
        builder.Property(s => s.Aciklama).HasMaxLength(200);
        builder.Property(s => s.Ucret).HasPrecision(18, 2);
    }
}
