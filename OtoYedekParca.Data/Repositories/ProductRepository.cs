using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using OtoYedekParca.Core.Entities;
using OtoYedekParca.Core.Interfaces;
using OtoYedekParca.Data.Context;

namespace OtoYedekParca.Data.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly AppDbContext _context;

    public ProductRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Urun?> GetByIdAsync(int id)
    {
        return await _context.Urunler
            .Include(u => u.AlternatifKodlar)
            .Include(u => u.UyumluMarkalar)
            .Include(u => u.Kategori)
            .FirstOrDefaultAsync(u => u.Id == id);
    }

    public async Task<IEnumerable<Urun>> GetAllAsync()
    {
        return await _context.Urunler
            .AsNoTracking()
            .Include(u => u.AlternatifKodlar)
            .Include(u => u.UyumluMarkalar)
            .Include(u => u.Kategori)
            .ToListAsync();
    }

    public async Task<IEnumerable<Urun>> FindAsync(Expression<Func<Urun, bool>> predicate)
    {
        return await _context.Urunler
            .AsNoTracking()
            .Where(predicate).ToListAsync();
    }

    public async Task AddAsync(Urun urun)
    {
        await _context.Urunler.AddAsync(urun);
    }

    public void Update(Urun urun)
    {
        _context.Urunler.Update(urun);
    }

    public void Delete(Urun urun)
    {
        _context.Urunler.Remove(urun);
    }

    public async Task<IEnumerable<Urun>> GetByBrandIdAsync(int markaId)
    {
        return await _context.Urunler
            .AsNoTracking()
            .Include(u => u.AlternatifKodlar)
            .Include(u => u.UyumluMarkalar)
            .Include(u => u.Kategori)
            .Where(u => u.UyumluMarkalar.Any(m => m.Id == markaId))
            .ToListAsync();
    }

    public async Task<IEnumerable<Urun>> SearchAsync(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return await GetAllAsync();

        var cleanSearch = query.Replace(" ", "").Replace("-", "").Trim().ToLower();
        var searchKey = query.ToLower();
        var q = $"%{query}%";

        return await _context.Urunler
            .AsNoTracking()
            .Include(u => u.AlternatifKodlar)
            .Include(u => u.UyumluMarkalar)
            .Include(u => u.Kategori)
            .Where(u => 
                (u.ParcaAdi != null && u.ParcaAdi.ToLower().Contains(searchKey)) ||
                (u.UreticiFirma != null && u.UreticiFirma.ToLower().Contains(searchKey)) ||
                (u.RafKodu != null && u.RafKodu.Replace(" ", "").Replace("-", "").ToLower().Contains(cleanSearch)) ||
                (u.Barkod != null && u.Barkod.Replace(" ", "").Replace("-", "").ToLower().Contains(cleanSearch)) ||
                u.AlternatifKodlar.Any(a => a.Kod != null && a.Kod.Replace(" ", "").Replace("-", "").ToLower().Contains(cleanSearch)))
            .ToListAsync();
    }

    public async Task UpdateStockAsync(int urunId, int yeniStok)
    {
        var urun = await _context.Urunler.FindAsync(urunId);
        if (urun != null)
        {
            urun.StokMiktari = yeniStok;
            urun.GuncellenmeTarihi = DateTime.UtcNow;
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException ex)
            {
                throw new Exception("Ürün stoku başka bir işlem tarafından güncellendi. Lütfen sayfayı yenileyip tekrar deneyin.", ex);
            }
        }
    }

    public async Task<IEnumerable<Urun>> GetUpdatedProductsAsync(DateTime since)
    {
        var utcSince = since.ToUniversalTime();
        
        return await _context.Urunler
            .AsNoTracking()
            .Include(u => u.AlternatifKodlar)
            .Include(u => u.UyumluMarkalar)
            .Include(u => u.Kategori)
            .Where(u => u.GuncellenmeTarihi >= utcSince)
            .ToListAsync();
    }
}
