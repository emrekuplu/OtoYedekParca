using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OtoYedekParca.Core.Entities;

namespace OtoYedekParca.Data.Configurations;

public class StokHareketiConfiguration : IEntityTypeConfiguration<StokHareketi>
{
    public void Configure(EntityTypeBuilder<StokHareketi> builder)
    {
        builder.ToTable("StokHareketleri");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.BirimSatisFiyati)
               .HasPrecision(18, 2);

        builder.Property(s => s.IslemTarihi)
               .HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasIndex(s => s.IslemTarihi);
        builder.HasIndex(s => s.UrunId);

        builder.HasOne(s => s.Urun)
               .WithMany()
               .HasForeignKey(s => s.UrunId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
