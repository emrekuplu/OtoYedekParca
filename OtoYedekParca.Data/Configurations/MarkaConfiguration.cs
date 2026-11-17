using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OtoYedekParca.Core.Entities;

namespace OtoYedekParca.Data.Configurations;

public class MarkaConfiguration : IEntityTypeConfiguration<Marka>
{
    public void Configure(EntityTypeBuilder<Marka> builder)
    {
        builder.HasKey(m => m.Id);
        
        builder.Property(m => m.Ad)
               .IsRequired()
               .HasMaxLength(100);
    }
}
