using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OtoYedekParca.Core.Entities;

namespace OtoYedekParca.Data.Configurations;

public class ParcaBarkodKodConfiguration : IEntityTypeConfiguration<ParcaBarkodKod>
{
    public void Configure(EntityTypeBuilder<ParcaBarkodKod> builder)
    {
        builder.HasKey(p => p.Id);
        
        builder.HasIndex(p => p.Kod);

        builder.HasOne(p => p.Urun)
               .WithMany(u => u.AlternatifKodlar)
               .HasForeignKey(p => p.UrunId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
