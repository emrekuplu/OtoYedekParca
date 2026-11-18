using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OtoYedekParca.Core.Interfaces;
using OtoYedekParca.Core.Results;
using OtoYedekParca.Data.Context;
using OtoYedekParca.Service.Interfaces;

namespace OtoYedekParca.Service.Services;

public class BackupService : IBackupService
{
    private readonly Microsoft.Extensions.DependencyInjection.IServiceScopeFactory _scopeFactory;

    public BackupService(Microsoft.Extensions.DependencyInjection.IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public async Task<ServiceResult<string>> BackupDatabaseAsync(string filePath)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var backupData = new
            {
                BackupDate = DateTime.Now,
                Brands = await context.Markalar.AsNoTracking().ToListAsync(),
                Products = await context.Urunler
                    .Include(p => p.UyumluMarkalar)
                    .Include(p => p.AlternatifKodlar)
                    .AsNoTracking()
                    .ToListAsync(),
                StockMovements = await context.StokHareketleri.AsNoTracking().ToListAsync()
            };

            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                ReferenceHandler = ReferenceHandler.IgnoreCycles
            };

            await using var stream = File.Create(filePath);
            await JsonSerializer.SerializeAsync(stream, backupData, options);

            return ServiceResult<string>.Success(filePath, "Yedekleme başarıyla tamamlandı.");
        }
        catch (Exception ex)
        {
            return ServiceResult<string>.Error($"Yedekleme sırasında bir hata oluştu: {ex.Message}");
        }
    }

    public async Task<ServiceResult<bool>> RestoreDatabaseAsync(string filePath)
    {
        try
        {
            if (!File.Exists(filePath))
                return ServiceResult<bool>.Error("Seçilen yedek dosyası bulunamadı.");

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                ReferenceHandler = ReferenceHandler.IgnoreCycles
            };

            BackupDto? backupData;
            await using (var stream = File.OpenRead(filePath))
            {
                backupData = await JsonSerializer.DeserializeAsync<BackupDto>(stream, options);
            }

            if (backupData == null || (backupData.Brands == null && backupData.Products == null))
                return ServiceResult<bool>.Error("Yedek dosyası bozuk veya beklenen formatta değil.");

            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            using var transaction = await context.Database.BeginTransactionAsync();

            try
            {
                context.ChangeTracker.AutoDetectChangesEnabled = false;

                await context.Database.ExecuteSqlRawAsync("TRUNCATE TABLE \"Markalar\", \"Urunler\", \"ParcaBarkodKodlari\", \"UrunMarkalar\", \"StokHareketleri\" CASCADE;");

                var brands = backupData.Brands ?? new System.Collections.Generic.List<OtoYedekParca.Core.Entities.Marka>();
                var products = backupData.Products ?? new System.Collections.Generic.List<OtoYedekParca.Core.Entities.Urun>();
                var stockMovements = backupData.StockMovements ?? new System.Collections.Generic.List<OtoYedekParca.Core.Entities.StokHareketi>();

                await context.Markalar.AddRangeAsync(brands);

                var brandsById = brands.ToDictionary(b => b.Id);
                foreach (var product in products)
                {
                    var relMarkalar = product.UyumluMarkalar?.ToList() ?? new System.Collections.Generic.List<OtoYedekParca.Core.Entities.Marka>();
                    product.UyumluMarkalar?.Clear();

                    foreach (var rm in relMarkalar)
                    {
                        if (brandsById.TryGetValue(rm.Id, out var existingMarka))
                        {
                            product.UyumluMarkalar ??= new System.Collections.Generic.List<OtoYedekParca.Core.Entities.Marka>();
                            product.UyumluMarkalar.Add(existingMarka);
                        }
                    }
                }

                await context.Urunler.AddRangeAsync(products);
                await context.SaveChangesAsync();

                var validProductIds = products.Select(p => p.Id).ToHashSet();
                var validMovements = stockMovements
                    .Where(sm => validProductIds.Contains(sm.UrunId))
                    .Select(sm =>
                    {
                        sm.Urun = null;
                        return sm;
                    });

                foreach (var batch in validMovements.Chunk(2000))
                {
                    await context.StokHareketleri.AddRangeAsync(batch);
                    await context.SaveChangesAsync();
                }

                await context.Database.ExecuteSqlRawAsync(@"
                    SELECT setval(pg_get_serial_sequence('""Markalar""', 'Id'), coalesce(max(""Id""), 1), max(""Id"") IS NOT null) FROM ""Markalar"";
                    SELECT setval(pg_get_serial_sequence('""Urunler""', 'Id'), coalesce(max(""Id""), 1), max(""Id"") IS NOT null) FROM ""Urunler"";
                    SELECT setval(pg_get_serial_sequence('""ParcaBarkodKodlari""', 'Id'), coalesce(max(""Id""), 1), max(""Id"") IS NOT null) FROM ""ParcaBarkodKodlari"";
                    SELECT setval(pg_get_serial_sequence('""StokHareketleri""', 'Id'), coalesce(max(""Id""), 1), max(""Id"") IS NOT null) FROM ""StokHareketleri"";
                ");

                await transaction.CommitAsync();

                return ServiceResult<bool>.Success(true, "Yedekten dönme işlemi başarıyla tamamlandı.");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return ServiceResult<bool>.Error($"Veritabanı geri yüklenirken hata oluştu: {ex.Message}");
            }
            finally
            {
                context.ChangeTracker.AutoDetectChangesEnabled = true;
            }
        }
        catch (Exception ex)
        {
            return ServiceResult<bool>.Error($"Yedek dosyası okunurken hata oluştu: {ex.Message}");
        }
    }
}

public class BackupDto
{
    public DateTime BackupDate { get; set; }
    public System.Collections.Generic.List<OtoYedekParca.Core.Entities.Marka> Brands { get; set; } = new();
    public System.Collections.Generic.List<OtoYedekParca.Core.Entities.Urun> Products { get; set; } = new();
    public System.Collections.Generic.List<OtoYedekParca.Core.Entities.StokHareketi> StockMovements { get; set; } = new();
}
