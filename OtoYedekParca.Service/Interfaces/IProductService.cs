using OtoYedekParca.Core.DTOs;
using OtoYedekParca.Core.Enums;
using OtoYedekParca.Core.Results;

namespace OtoYedekParca.Service.Interfaces;

public interface IProductService
{
    Task<ServiceResult<IEnumerable<UrunKartDto>>> GetAllProductsAsync();
    Task<ServiceResult<IEnumerable<UrunKartDto>>> GetProductsByBrandAsync(int markaId);
    Task<ServiceResult<IEnumerable<UrunKartDto>>> SearchProductsAsync(string query);
    Task<ServiceResult<UrunDetayDto>> GetProductByIdAsync(int id);
    Task<ServiceResult<int>> DecreaseStockAsync(int urunId, int adet = 1);
    Task<ServiceResult<int>> IncreaseStockAsync(int urunId, int adet = 1);
    Task<ServiceResult> CreateProductAsync(UrunKayitDto dto);
    Task<ServiceResult> UpdateProductAsync(int id, UrunKayitDto dto);
    Task<ServiceResult> DeleteProductAsync(int id);
    Task<ServiceResult<DashboardIstatistikDto>> GetDashboardStatsAsync();
    Task<ServiceResult<IEnumerable<UrunKartDto>>> GetUpdatedProductsAsync(DateTime since);
    Task<ServiceResult<IEnumerable<SatisRaporDto>>> GetSatisRaporuAsync(DateTime baslangic, DateTime bitis, HareketTipi hareketTipi = HareketTipi.Satis);
    Task<ServiceResult<BarkodIslemSonucDto>> ProcessBarcodeScanAsync(string barcode, bool isDirectSale);
    Task<ServiceResult<UrunKartDto>> UndoLastBarcodeSaleAsync(int urunId);
    Task<ServiceResult> CancelStockMovementAsync(int urunId, DateTime baslangicTarihi, DateTime bitisTarihi, HareketTipi hareketTipi);
}
