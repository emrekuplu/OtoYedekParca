using OtoYedekParca.Core.Interfaces;
using OtoYedekParca.Data.Context;

namespace OtoYedekParca.Data.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;

    public IProductRepository Products { get; }
    public IBrandRepository Brands { get; }

    public UnitOfWork(AppDbContext context, IProductRepository products, IBrandRepository brands)
    {
        _context = context;
        Products = products;
        Brands = brands;
    }

    public async Task<int> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync();
    }

    public void Dispose()
    {
        _context.Dispose();
        GC.SuppressFinalize(this);
    }
}
