using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SurucuKursu.Entities.Entities;

namespace SurucuKursu.DataAccess.Configurations;

public class EgitmenConfiguration : KisiConfiguration<Egitmen>
{
    public override void Configure(EntityTypeBuilder<Egitmen> builder)
    {
        base.Configure(builder);
        builder.ToTable("Egitmenler");
    }
}
