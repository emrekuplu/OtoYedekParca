using System.Linq.Expressions;
using OtoYedekParca.Core.Entities;

namespace OtoYedekParca.Core.Interfaces;

public interface IProductRepository
{
    Task<Urun?> GetByIdAsync(int id);
    Task<IEnumerable<Urun>> GetAllAsync();
    Task<IEnumerable<Urun>> FindAsync(Expression<Func<Urun, bool>> predicate);
    
    Task AddAsync(Urun urun);
    void Update(Urun urun);
    void Delete(Urun urun);

    Task<IEnumerable<Urun>> GetByBrandIdAsync(int markaId);
    Task<IEnumerable<Urun>> SearchAsync(string query);
    Task UpdateStockAsync(int urunId, int yeniStok);
    Task<IEnumerable<Urun>> GetUpdatedProductsAsync(DateTime since);
}
