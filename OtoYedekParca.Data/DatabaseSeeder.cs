using Microsoft.EntityFrameworkCore;
using OtoYedekParca.Core.Entities;
using OtoYedekParca.Core.Enums;
using OtoYedekParca.Data.Context;

namespace OtoYedekParca.Data;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(AppDbContext context)
    {
        if (await context.Urunler.AnyAsync())
            return;

        // Migration HasData ile gelen kategorilerin PostgreSQL sequence değerini senkronize et
        await context.Database.ExecuteSqlRawAsync(@"
            SELECT setval(pg_get_serial_sequence('""Kategoriler""', 'Id'), coalesce(max(""Id""), 1), max(""Id"") IS NOT null) FROM ""Kategoriler"";
        ");

        // 1. Temel Kategoriler
        var hedefKategoriAdlari = new[]
        {
            "Periyodik Bakım",
            "Fren Sistemi",
            "Motor & Mekanik",
            "Madeni Yağlar",
            "Elektrik"
        };

        var mevcutKategoriler = await context.Kategoriler.ToListAsync();
        var seciliKategoriler = new List<Kategori>();

        foreach (var ad in hedefKategoriAdlari)
        {
            var mevcut = mevcutKategoriler.FirstOrDefault(k => k.Ad.Equals(ad, StringComparison.OrdinalIgnoreCase));
            if (mevcut == null)
            {
                mevcut = new Kategori { Ad = ad, UstKategoriId = null };
                await context.Kategoriler.AddAsync(mevcut);
            }
            seciliKategoriler.Add(mevcut);
        }

        // 2. Araç Markaları (Urun.UyumluMarkalar için gerçek araç markalarını al / eksikse ekle)
        var aracMarkaAdlari = new[] { "Renault", "Fiat", "Ford", "Toyota", "Honda" };
        var mevcutMarkalar = await context.Markalar.ToListAsync();
        var markaSozluk = new Dictionary<string, Marka>(StringComparer.OrdinalIgnoreCase);

        foreach (var ad in aracMarkaAdlari)
        {
            var mevcut = mevcutMarkalar.FirstOrDefault(m => m.Ad.Equals(ad, StringComparison.OrdinalIgnoreCase));
            if (mevcut == null)
            {
                mevcut = new Marka
                {
                    Ad = ad,
                    LogoYolu = $"Assets/Logos/{ad.ToLowerInvariant()}.png"
                };
                await context.Markalar.AddAsync(mevcut);
            }
            markaSozluk[ad] = mevcut;
        }

        await context.SaveChangesAsync();

        // 3. 500 Adet Gerçekçi Oto Yedek Parça Üretimi (Araç modeli -> Araç markası eşleşmeli)
        var parcaAdlari = new[]
        {
            "Hava Filtresi",
            "Yağ Filtresi",
            "Ön Fren Balatası",
            "Debriyaj Seti",
            "Buji",
            "Rotil"
        };

        var aracVeMarkalar = new (string Model, string MarkaAdi)[]
        {
            ("Clio 4", "Renault"),
            ("Megane", "Renault"),
            ("Egea", "Fiat"),
            ("Focus", "Ford"),
            ("Corolla", "Toyota"),
            ("Civic", "Honda")
        };

        var ureticiFirmalar = new[]
        {
            "Bosch",
            "Valeo",
            "Mais",
            "Opar",
            "Castrol",
            "Delphi",
            "LUK",
            "NGK"
        };

        var random = new Random();
        var urunler = new List<Urun>(500);
        var simdiUtc = DateTime.UtcNow;

        for (int i = 1; i <= 500; i++)
        {
            var parca = parcaAdlari[random.Next(parcaAdlari.Length)];
            var aracSecim = aracVeMarkalar[random.Next(aracVeMarkalar.Length)];
            var ureticiFirma = ureticiFirmalar[random.Next(ureticiFirmalar.Length)];
            var uyumluMarka = markaSozluk[aracSecim.MarkaAdi];
            var kategori = seciliKategoriler[random.Next(seciliKategoriler.Count)];

            var satisFiyati = Math.Round((decimal)(random.Next(50, 5000) + random.NextDouble()), 2);
            if (satisFiyati > 5000m) satisFiyati = 5000m;
            var alisFiyati = Math.Round(satisFiyati * 0.72m, 2);

            var rafSira = (char)('A' + random.Next(0, 8));
            var rafNo = random.Next(1, 21);

            var urun = new Urun
            {
                ParcaAdi = $"{parca} - {aracSecim.Model}",
                UreticiFirma = ureticiFirma,
                Barkod = "8690000000000" + i,
                RafKodu = $"{rafSira}-{rafNo}",
                StokMiktari = random.Next(0, 101),
                AlisFiyati = alisFiyati,
                SatisFiyati = satisFiyati,
                KritikStok = 3,
                KategoriId = kategori.Id,
                GuncellenmeTarihi = simdiUtc,
                UyumluMarkalar = new List<Marka> { uyumluMarka }
            };

            urunler.Add(urun);
        }

        await context.Urunler.AddRangeAsync(urunler);

        // 4. Rastgele Seçilen 100 Ürün İçin Bugüne Ait Satış ve Giriş Hareketleri
        var secilenUrunler = urunler
            .OrderBy(_ => random.Next())
            .Take(100)
            .ToList();

        var hareketler = new List<StokHareketi>(200);
        foreach (var urun in secilenUrunler)
        {
            hareketler.Add(new StokHareketi
            {
                Urun = urun,
                HareketTipi = HareketTipi.Giris,
                Adet = random.Next(1, 16),
                BirimSatisFiyati = urun.SatisFiyati,
                IslemTarihi = simdiUtc
            });

            hareketler.Add(new StokHareketi
            {
                Urun = urun,
                HareketTipi = HareketTipi.Satis,
                Adet = random.Next(1, 6),
                BirimSatisFiyati = urun.SatisFiyati,
                IslemTarihi = simdiUtc
            });
        }

        await context.StokHareketleri.AddRangeAsync(hareketler);
        await context.SaveChangesAsync();
    }
}
