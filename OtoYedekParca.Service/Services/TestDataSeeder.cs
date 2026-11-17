using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OtoYedekParca.Core.Entities;
using OtoYedekParca.Data.Context;
using OtoYedekParca.Service.Interfaces;

namespace OtoYedekParca.Service.Services;

public class TestDataSeeder : ITestDataSeeder
{
    private readonly IServiceScopeFactory _scopeFactory;

    public TestDataSeeder(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public async Task SeedDummyProductsAsync(int count = 10000)
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var currentCount = await context.Urunler.CountAsync();
        if (currentCount >= 5)
            return;

        var brands = await context.Markalar.ToListAsync();
        var categories = await context.Kategoriler.Where(k => k.UstKategoriId != null).ToListAsync();
        if (!categories.Any())
        {
            categories = await context.Kategoriler.ToListAsync();
        }

        if (!brands.Any() || !categories.Any())
        {
            if (!brands.Any())
            {
                var dummyBrands = new[] { "Bosch", "Valeo", "Ferodo", "Mann Filter", "TRW", "Sachs", "Brembo", "Febi", "Monroe" };
                foreach (var b in dummyBrands)
                {
                    brands.Add(new Marka { Ad = b, LogoYolu = "" });
                }
                await context.Markalar.AddRangeAsync(brands);
                await context.SaveChangesAsync();
            }
            if (!categories.Any())
            {
                var cat = new Kategori { Ad = "Genel Yedek Parça" };
                context.Kategoriler.Add(cat);
                await context.SaveChangesAsync();
                categories.Add(cat);
            }
        }

        var partNames = new[] { 
            "Ön Fren Balatası", "Hava Filtresi", "Yağ Filtresi", "Polen Filtresi", "Ön Amortisör", 
            "Triger Seti", "V Kayışı", "Fren Diski", "Salıncak Sol", "Rot Başı",
            "Oksijen Sensörü", "Krank Sensörü", "Eksantrik Sensörü", "Silindir Kapak Contası", "Karter Contası",
            "Far Sol", "Stop Sağ", "Sinyal Kolu", "Şanzıman Kulağı", "Motor Kulağı", "Debriyaj Seti", "Volan" 
        };
        var random = new Random();
        var newProducts = new List<Urun>();

        for (int i = 0; i < count; i++)
        {
            var brand = brands[random.Next(brands.Count)];
            var category = categories[random.Next(categories.Count)];
            var alis = random.Next(100, 2501);
            var satis = alis * (1 + (random.Next(30, 61) / 100m));
            var rafRow = (char)('A' + random.Next(0, 8)); // A-H
            var rafCol = random.Next(1, 21); // 1-20

            var guidStr = Guid.NewGuid().ToString("N");
            var barkod = "869" + guidStr.Substring(0, 10).ToUpper();
            var oemKod = guidStr.Substring(10, 7).ToUpper();

            var urun = new Urun
            {
                ParcaAdi = partNames[random.Next(partNames.Length)],
                UreticiFirma = brand.Ad,
                Barkod = barkod,
                StokMiktari = random.Next(0, 41),
                KritikStok = 3,
                AlisFiyati = alis,
                SatisFiyati = Math.Round(satis, 2),
                RafKodu = $"{rafRow}-{rafCol}",
                KategoriId = category.Id,
                GuncellenmeTarihi = DateTime.UtcNow,
                UyumluMarkalar = new List<Marka> { brand },
                AlternatifKodlar = new List<ParcaBarkodKod>
                {
                    new ParcaBarkodKod { Kod = oemKod, KodTipi = OtoYedekParca.Core.Enums.KodTipi.OEM }
                }
            };

            newProducts.Add(urun);
        }

        try
        {
            context.ChangeTracker.AutoDetectChangesEnabled = false;
            
            var batches = newProducts.Chunk(2000);
            foreach (var batch in batches)
            {
                await context.Urunler.AddRangeAsync(batch);
                await context.SaveChangesAsync();
            }
        }
        finally
        {
            context.ChangeTracker.AutoDetectChangesEnabled = true;
        }
    }

    public async Task ClearDummyProductsAsync()
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        
        await context.Database.ExecuteSqlRawAsync("TRUNCATE TABLE \"Urunler\" RESTART IDENTITY CASCADE;");
    }

    public async Task SyncBrandsAsync()
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var officialBrands = new List<string>
        {
            "Alfa Romeo", "Alpine", "Audi", "Bentley", "BMW", "BYD", "Chery", "Chevrolet", 
            "Citroën", "Cupra", "Dacia", "DS Automobiles", "Fiat", "Ford", "Geely", "Honda", 
            "Hyundai", "Infiniti", "Jaecoo", "Jaguar", "Jeep", "Kia", "Lada", "Land Rover", 
            "Lexus", "Mazda", "Mercedes-Benz", "MG", "MINI", "Mitsubishi", "Nissan", "Opel", 
            "Peugeot", "Polestar", "Porsche", "Renault", "Seat", "Skoda", "Smart", "SsangYong", 
            "Subaru", "Suzuki", "Tofaş", "Togg", "Toyota", "Vauxhall", "Volkswagen", "Volvo"
        };

        var existingBrands = await context.Markalar.Include(m => m.Urunler).ToListAsync();
        
        var digerBrand = existingBrands.FirstOrDefault(b => b.Ad == "Diğer");
        if (digerBrand == null)
        {
            digerBrand = new Marka { Ad = "Diğer", LogoYolu = "Assets/Logos/default.png" };
            context.Markalar.Add(digerBrand);
            await context.SaveChangesAsync();
            existingBrands.Add(digerBrand);
        }

        var brandsToDelete = existingBrands.Where(b => !officialBrands.Contains(b.Ad) && b.Ad != "Diğer").ToList();

        foreach (var b in brandsToDelete)
        {
            // Varsa bağlı parçaların foreign key hatası vermemesi için 'Diğer' markasına taşı
            if (b.Urunler.Any())
            {
                foreach (var u in b.Urunler.ToList())
                {
                    u.UyumluMarkalar.Remove(b);
                    if (!u.UyumluMarkalar.Any(m => m.Id == digerBrand.Id))
                    {
                        u.UyumluMarkalar.Add(digerBrand);
                    }
                }
            }
            context.Markalar.Remove(b);
        }
        await context.SaveChangesAsync();

        // Yeni eklenen binek markaları veritabanına ekle
        foreach (var brandName in officialBrands)
        {
            if (!existingBrands.Any(b => b.Ad == brandName))
            {
                var cleanName = brandName.ToLowerInvariant().Replace(" ", "-").Replace("ö", "o").Replace("ş", "s").Replace("ë", "e");
                context.Markalar.Add(new Marka { Ad = brandName, LogoYolu = $"Assets/Logos/{cleanName}.png" });
            }
        }
        await context.SaveChangesAsync();
    }
}
