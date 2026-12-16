using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurucuKursu.Entities.Common;

namespace SurucuKursu.DataAccess.Configurations;

/// <summary>
/// Kisi'den türeyen tüm tabloların (Kursiyer, Egitmen) ortak sütun ayarları.
/// Generic ve soyut: alt sınıflar base.Configure(...) çağırıp kendi ayarlarını ekler.
/// </summary>
public abstract class KisiConfiguration<T> : IEntityTypeConfiguration<T> where T : Kisi
{
    /// <summary>Kursiyer ve eğitmen tablolarında ortak olan kişi alanlarının ayarları (T.C. no benzersiz).</summary>
    public virtual void Configure(EntityTypeBuilder<T> builder)
    {
        builder.Property(k => k.TcNo).HasMaxLength(11).IsRequired();
        builder.HasIndex(k => k.TcNo).IsUnique();

        builder.Property(k => k.Ad).HasMaxLength(50).IsRequired();
        builder.Property(k => k.Soyad).HasMaxLength(50).IsRequired();
        builder.Property(k => k.Telefon).HasMaxLength(11).IsRequired();
        builder.Property(k => k.Email).HasMaxLength(100);
    }
}
