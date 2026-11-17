using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using OtoYedekParca.Core.DTOs;
using OtoYedekParca.Core.Entities;
using OtoYedekParca.Core.Interfaces;
using OtoYedekParca.Data.Context;

namespace OtoYedekParca.Data.Repositories;

public class BrandRepository : IBrandRepository
{
    private readonly AppDbContext _context;

    public BrandRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Marka?> GetByIdAsync(int id)
    {
        return await _context.Markalar.FindAsync(id);
    }

    public async Task<IEnumerable<Marka>> GetAllAsync()
    {
        return await _context.Markalar.AsNoTracking().ToListAsync();
    }

    public async Task<IEnumerable<Marka>> FindAsync(Expression<Func<Marka, bool>> predicate)
    {
        return await _context.Markalar.AsNoTracking().Where(predicate).ToListAsync();
    }

    public async Task AddAsync(Marka marka)
    {
        await _context.Markalar.AddAsync(marka);
    }

    public void Update(Marka marka)
    {
        _context.Markalar.Update(marka);
    }

    public void Delete(Marka marka)
    {
        _context.Markalar.Remove(marka);
    }

    public async Task<IEnumerable<MarkaUrunAdetDto>> GetAllWithProductCountAsync()
    {
        return await _context.Markalar
            .AsNoTracking()
            .Select(m => new MarkaUrunAdetDto
            {
                MarkaId = m.Id,
                MarkaAdi = m.Ad,
                LogoPath = m.LogoYolu,
                UrunAdedi = m.Urunler.Count
            })
            .ToListAsync();
    }
}
