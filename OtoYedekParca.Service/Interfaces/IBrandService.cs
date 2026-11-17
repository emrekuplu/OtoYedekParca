using OtoYedekParca.Core.DTOs;
using OtoYedekParca.Core.Results;

namespace OtoYedekParca.Service.Interfaces;

public interface IBrandService
{
    Task<ServiceResult<IEnumerable<MarkaUrunAdetDto>>> GetAllBrandsWithCountAsync();
    Task<ServiceResult> SeedDefaultBrandsAsync();
    Task<ServiceResult<OtoYedekParca.Core.Entities.Marka>> CreateBrandAsync(string brandName);
    Task<ServiceResult> DeleteBrandAsync(int brandId);
    Task<ServiceResult> UpdateBrandAsync(int brandId, string newBrandName);
}
