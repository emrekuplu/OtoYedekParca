using System.Linq.Expressions;
using OtoYedekParca.Core.DTOs;
using OtoYedekParca.Core.Entities;

namespace OtoYedekParca.Core.Interfaces;

public interface IBrandRepository
{
    Task<Marka?> GetByIdAsync(int id);
    Task<IEnumerable<Marka>> GetAllAsync();
    Task<IEnumerable<Marka>> FindAsync(Expression<Func<Marka, bool>> predicate);
    
    Task AddAsync(Marka marka);
    void Update(Marka marka);
    void Delete(Marka marka);

    Task<IEnumerable<MarkaUrunAdetDto>> GetAllWithProductCountAsync();
}
