using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurucuKursu.Entities.Entities;

namespace SurucuKursu.DataAccess.Configurations;

/// <summary>Kullanicilar tablosunun ayarları (Fluent API).</summary>
public class KullaniciConfiguration : IEntityTypeConfiguration<Kullanici>
{
    /// <summary>Tablo adı, benzersiz kullanıcı adı ve eğitmen/kursiyer ilişkileri burada tanımlanır; bir kişinin en fazla bir hesabı olabilir.</summary>
    public void Configure(EntityTypeBuilder<Kullanici> builder)
    {
        builder.ToTable("Kullanicilar");

        builder.Property(k => k.KullaniciAdi).HasMaxLength(30).IsRequired();
        builder.HasIndex(k => k.KullaniciAdi).IsUnique();
        builder.Property(k => k.SifreHash).HasMaxLength(200).IsRequired();
        builder.Property(k => k.Email).HasMaxLength(100);
        builder.HasIndex(k => k.Email);
        builder.Property(k => k.Rol).HasConversion<string>().HasMaxLength(20);

        builder.HasOne(k => k.Egitmen).WithMany().HasForeignKey(k => k.EgitmenId);
        builder.HasOne(k => k.Kursiyer).WithMany().HasForeignKey(k => k.KursiyerId);

        // Bir eğitmenin / kursiyerin en fazla bir hesabı olabilir (NULL değerler serbest)
        builder.HasIndex(k => k.EgitmenId).IsUnique();
        builder.HasIndex(k => k.KursiyerId).IsUnique();
    }
}
