using OtoYedekParca.Core.DTOs;
using OtoYedekParca.Core.Entities;
using OtoYedekParca.Core.Interfaces;
using OtoYedekParca.Core.Results;
using OtoYedekParca.Service.Interfaces;

using Microsoft.Extensions.DependencyInjection;

namespace OtoYedekParca.Service.Services;

public class BrandService : IBrandService
{
    private readonly IServiceScopeFactory _scopeFactory;

    public BrandService(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public async Task<ServiceResult<IEnumerable<MarkaUrunAdetDto>>> GetAllBrandsWithCountAsync()
    {
        using var scope = _scopeFactory.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var result = await unitOfWork.Brands.GetAllWithProductCountAsync();
        return ServiceResult<IEnumerable<MarkaUrunAdetDto>>.Success(result);
    }

    public async Task<ServiceResult> SeedDefaultBrandsAsync()
    {
        using var scope = _scopeFactory.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var existingBrands = await unitOfWork.Brands.GetAllAsync();

        var defaultBrands = new List<Marka>
        {
            new() { Ad = "Fiat", LogoYolu = "Assets/Logos/fiat.png" },
            new() { Ad = "Renault", LogoYolu = "Assets/Logos/renault.png" },
            new() { Ad = "Dacia", LogoYolu = "Assets/Logos/dacia.png" },
            new() { Ad = "Volkswagen", LogoYolu = "Assets/Logos/volkswagen.png" },
            new() { Ad = "Ford", LogoYolu = "Assets/Logos/ford.png" },
            new() { Ad = "Opel", LogoYolu = "Assets/Logos/opel.png" },
            new() { Ad = "Peugeot", LogoYolu = "Assets/Logos/peugeot.png" },
            new() { Ad = "Citroën", LogoYolu = "Assets/Logos/citroen.png" },
            new() { Ad = "Toyota", LogoYolu = "Assets/Logos/toyota.png" },
            new() { Ad = "Hyundai", LogoYolu = "Assets/Logos/hyundai.png" },
            new() { Ad = "Honda", LogoYolu = "Assets/Logos/honda.png" },
            new() { Ad = "Kia", LogoYolu = "Assets/Logos/kia.png" },
            new() { Ad = "Skoda", LogoYolu = "Assets/Logos/skoda.png" },
            new() { Ad = "Seat", LogoYolu = "Assets/Logos/seat.png" },
            new() { Ad = "Audi", LogoYolu = "Assets/Logos/audi.png" },
            new() { Ad = "BMW", LogoYolu = "Assets/Logos/bmw.png" },
            new() { Ad = "Mercedes-Benz", LogoYolu = "Assets/Logos/mercedes-benz.png" },
            new() { Ad = "Nissan", LogoYolu = "Assets/Logos/nissan.png" },
            new() { Ad = "Mitsubishi", LogoYolu = "Assets/Logos/mitsubishi.png" },
            new() { Ad = "Isuzu", LogoYolu = "Assets/Logos/isuzu.png" },
            new() { Ad = "Chevrolet", LogoYolu = "Assets/Logos/chevrolet.png" },
            new() { Ad = "Volvo", LogoYolu = "Assets/Logos/volvo.png" },
            new() { Ad = "Chery", LogoYolu = "Assets/Logos/chery.png" },
            new() { Ad = "Togg", LogoYolu = "Assets/Logos/togg.png" },
            new() { Ad = "Iveco", LogoYolu = "Assets/Logos/iveco.png" },
            new() { Ad = "Diğer", LogoYolu = "Assets/Logos/other.png" }
        };

        foreach (var brand in defaultBrands)
        {
            var existing = existingBrands.FirstOrDefault(b => b.Ad.Equals(brand.Ad, StringComparison.OrdinalIgnoreCase));
            if (existing == null)
            {
                await unitOfWork.Brands.AddAsync(brand);
            }
            else if (string.IsNullOrEmpty(existing.LogoYolu) || existing.LogoYolu != brand.LogoYolu)
            {
                existing.LogoYolu = brand.LogoYolu;
                unitOfWork.Brands.Update(existing);
            }
        }

        await unitOfWork.SaveChangesAsync();
        return ServiceResult.Success("Varsayılan markalar başarıyla eklendi.");
    }

    public async Task<ServiceResult<Marka>> CreateBrandAsync(string brandName)
    {
        if (string.IsNullOrWhiteSpace(brandName))
            return ServiceResult<Marka>.Error("Marka adı boş olamaz.");

        using var scope = _scopeFactory.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var cleanName = brandName.Trim();
        var existing = await unitOfWork.Brands.FindAsync(b => b.Ad.ToLower() == cleanName.ToLower());
        if (existing.Any())
            return ServiceResult<Marka>.Error("Bu marka zaten kayıtlı.");

        var cleanLower = cleanName.ToLower().Replace(" ", "").Replace("-", "");
        var newBrand = new Marka
        {
            Ad = cleanName,
            LogoYolu = $"Assets/Logos/{cleanLower}.png"
        };

        await unitOfWork.Brands.AddAsync(newBrand);
        await unitOfWork.SaveChangesAsync();

        return ServiceResult<Marka>.Success(newBrand, "Marka başarıyla eklendi.");
    }

    public async Task<ServiceResult> DeleteBrandAsync(int brandId)
    {
        using var scope = _scopeFactory.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var brand = await unitOfWork.Brands.GetByIdAsync(brandId);
        if (brand == null)
            return ServiceResult.Error("Marka bulunamadı.");

        var products = await unitOfWork.Products.GetByBrandIdAsync(brandId);
        if (products.Any())
        {
            return ServiceResult.Error("Bu markaya ait parçalar bulunmaktadır. Parçaları silmeden veya markasını değiştirmeden markayı silemezsiniz!");
        }

        unitOfWork.Brands.Delete(brand);
        await unitOfWork.SaveChangesAsync();
        return ServiceResult.Success("Marka başarıyla silindi.");
    }

    public async Task<ServiceResult> UpdateBrandAsync(int brandId, string newBrandName)
    {
        if (string.IsNullOrWhiteSpace(newBrandName))
            return ServiceResult.Error("Marka adı boş olamaz.");

        using var scope = _scopeFactory.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var cleanName = newBrandName.Trim();
        var brand = await unitOfWork.Brands.GetByIdAsync(brandId);
        if (brand == null)
            return ServiceResult.Error("Marka bulunamadı.");

        var existing = await unitOfWork.Brands.FindAsync(b => b.Id != brandId && b.Ad.ToLower() == cleanName.ToLower());
        if (existing.Any())
            return ServiceResult.Error("Bu marka adı zaten kayıtlı.");

        brand.Ad = cleanName;
        unitOfWork.Brands.Update(brand);
        await unitOfWork.SaveChangesAsync();
        return ServiceResult.Success("Marka adı başarıyla güncellendi.");
    }
}
