using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurucuKursu.Entities.Entities;

namespace SurucuKursu.DataAccess.Configurations;

public class DireksiyonDersiConfiguration : IEntityTypeConfiguration<DireksiyonDersi>
{
    public void Configure(EntityTypeBuilder<DireksiyonDersi> builder)
    {
        builder.ToTable("DireksiyonDersleri");

        builder.Property(d => d.Durum).HasConversion<string>().HasMaxLength(20);
        builder.Property(d => d.EgitmenNotu).HasMaxLength(500);

        builder.HasOne(d => d.Kursiyer).WithMany(k => k.Dersler).HasForeignKey(d => d.KursiyerId);
        builder.HasOne(d => d.Egitmen).WithMany(e => e.Dersler).HasForeignKey(d => d.EgitmenId);
        builder.HasOne(d => d.Arac).WithMany(a => a.Dersler).HasForeignKey(d => d.AracId);

        // Çakışma kontrolü sorgularını hızlandırır
        builder.HasIndex(d => new { d.EgitmenId, d.BaslangicZamani });
        builder.HasIndex(d => new { d.AracId, d.BaslangicZamani });
    }
}
