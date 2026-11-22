using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurucuKursu.Entities.Entities;

namespace SurucuKursu.DataAccess.Configurations;

public class KursiyerConfiguration : KisiConfiguration<Kursiyer>
{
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
