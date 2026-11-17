using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OtoYedekParca.Core.Entities;

namespace OtoYedekParca.Data.Configurations;

public class UrunConfiguration : IEntityTypeConfiguration<Urun>
{
    public void Configure(EntityTypeBuilder<Urun> builder)
    {
        builder.HasKey(u => u.Id);
        
        builder.Property(u => u.AlisFiyati).HasPrecision(18, 2);
        builder.Property(u => u.SatisFiyati).HasPrecision(18, 2);
        
        builder.Property(u => u.Xmin).IsRowVersion();
        
        builder.Property(u => u.GuncellenmeTarihi)
               .HasDefaultValueSql("CURRENT_TIMESTAMP")
               .ValueGeneratedOnAddOrUpdate()
               .Metadata.SetAfterSaveBehavior(Microsoft.EntityFrameworkCore.Metadata.PropertySaveBehavior.Save);
               
        builder.HasIndex(u => u.GuncellenmeTarihi);
               
        builder.HasIndex(u => u.ParcaAdi);
        builder.HasIndex(u => u.Barkod);
        builder.HasIndex(u => u.RafKodu);

        builder.HasMany(u => u.UyumluMarkalar)
               .WithMany(m => m.Urunler)
               .UsingEntity(j => j.ToTable("UrunMarkalar"));
    }
}
