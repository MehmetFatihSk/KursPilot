using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurucuKursu.Entities.Entities;

namespace SurucuKursu.DataAccess.Configurations;

/// <summary>Egitmenler tablosunun ayarları; kişi alanlarının ortak ayarları KisiConfiguration'dan gelir.</summary>
public class EgitmenConfiguration : KisiConfiguration<Egitmen>
{
    /// <summary>Önce ortak kişi ayarları uygulanır, ardından eğitmene özel ayarlar yapılır.</summary>
    public override void Configure(EntityTypeBuilder<Egitmen> builder)
    {
        base.Configure(builder);
        builder.ToTable("Egitmenler");
    }
}
