using System.Threading.Tasks;

namespace OtoYedekParca.Service.Interfaces;

public interface ITestDataSeeder
{
    Task SeedDummyProductsAsync(int count = 10000);
    Task ClearDummyProductsAsync();
    Task SyncBrandsAsync();
}
