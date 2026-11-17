using OtoYedekParca.Core.DTOs;
using OtoYedekParca.Core.Entities;
using OtoYedekParca.Core.Enums;
using OtoYedekParca.Core.Interfaces;
using OtoYedekParca.Core.Results;
using OtoYedekParca.Service.Interfaces;
using Microsoft.EntityFrameworkCore;

using Microsoft.Extensions.DependencyInjection;

namespace OtoYedekParca.Service.Services;

public class ProductService : IProductService
{
    private readonly IServiceScopeFactory _scopeFactory;

    public ProductService(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public async Task<ServiceResult<IEnumerable<UrunKartDto>>> GetAllProductsAsync()
    {
        using var scope = _scopeFactory.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var urunler = await unitOfWork.Products.GetAllAsync();
        var dtos = await Task.Run(() => urunler.Select(MapToUrunKartDto).ToList());
        return ServiceResult<IEnumerable<UrunKartDto>>.Success(dtos);
    }

    public async Task<ServiceResult<IEnumerable<UrunKartDto>>> GetProductsByBrandAsync(int markaId)
    {
        using var scope = _scopeFactory.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var urunler = await unitOfWork.Products.GetByBrandIdAsync(markaId);
        var dtos = await Task.Run(() => urunler.Select(MapToUrunKartDto).ToList());
        return ServiceResult<IEnumerable<UrunKartDto>>.Success(dtos);
    }

    public async Task<ServiceResult<IEnumerable<UrunKartDto>>> SearchProductsAsync(string query)
    {
        using var scope = _scopeFactory.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var urunler = await unitOfWork.Products.SearchAsync(query);
        var dtos = await Task.Run(() => urunler.Select(MapToUrunKartDto).ToList());
        return ServiceResult<IEnumerable<UrunKartDto>>.Success(dtos);
    }

    public async Task<ServiceResult> DecreaseStockAsync(int urunId, int adet = 1)
    {
        if (adet <= 0)
            return ServiceResult.Error("Düşülecek stok adedi 0'dan büyük olmalıdır.");

        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<OtoYedekParca.Data.Context.AppDbContext>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var urun = await unitOfWork.Products.GetByIdAsync(urunId);
        if (urun == null)
            return ServiceResult.Error("Ürün bulunamadı.");

        if (urun.StokMiktari < adet)
            return ServiceResult.Error("Yetersiz stok.");

        try
        {
            var stokHareketi = new StokHareketi
            {
                UrunId = urun.Id,
                HareketTipi = HareketTipi.Satis,
                Adet = adet,
                BirimSatisFiyati = urun.SatisFiyati,
                IslemTarihi = DateTime.UtcNow
            };

            await context.StokHareketleri.AddAsync(stokHareketi);
            await unitOfWork.Products.UpdateStockAsync(urunId, urun.StokMiktari - adet);
            return ServiceResult.Success("Stok başarıyla düşüldü.");
        }
        catch (Exception)
        {
            return ServiceResult.Error("Ürün başka bir terminalden güncellendi, lütfen listeyi yenileyin");
        }
    }

    public async Task<ServiceResult> IncreaseStockAsync(int urunId, int adet = 1)
    {
        if (adet <= 0)
            return ServiceResult.Error("Artırılacak stok adedi 0'dan büyük olmalıdır.");

        using var scope = _scopeFactory.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var urun = await unitOfWork.Products.GetByIdAsync(urunId);
        if (urun == null)
            return ServiceResult.Error("Ürün bulunamadı.");

        try
        {
            await unitOfWork.Products.UpdateStockAsync(urunId, urun.StokMiktari + adet);
            return ServiceResult.Success("Stok başarıyla artırıldı.");
        }
        catch (Exception)
        {
            return ServiceResult.Error("Ürün başka bir terminalden güncellendi, lütfen listeyi yenileyin");
        }
    }

    public async Task<ServiceResult<UrunDetayDto>> GetProductByIdAsync(int id)
    {
        using var scope = _scopeFactory.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var urun = await unitOfWork.Products.GetByIdAsync(id);
        if (urun == null)
            return ServiceResult<UrunDetayDto>.Error("Ürün bulunamadı.");

        var dto = new UrunDetayDto
        {
            Id = urun.Id,
            ParcaAdi = urun.ParcaAdi,
            UreticiFirma = urun.UreticiFirma,
            RafKodu = urun.RafKodu,
            Barkod = urun.Barkod,
            StokMiktari = urun.StokMiktari,
            AlisFiyati = urun.AlisFiyati,
            SatisFiyati = urun.SatisFiyati,
            KritikStok = urun.KritikStok,
            UyumluMarkaIdleri = urun.UyumluMarkalar?.Select(m => m.Id).ToList() ?? new List<int>(),
            AlternatifKodlar = urun.AlternatifKodlar?.Select(a => new ParcaBarkodKodDto
            {
                Kod = a.Kod,
                KodTipi = a.KodTipi
            }).ToList() ?? new List<ParcaBarkodKodDto>(),
            KategoriId = urun.KategoriId
        };

        return ServiceResult<UrunDetayDto>.Success(dto);
    }

    public async Task<ServiceResult> CreateProductAsync(UrunKayitDto dto)
    {
        using var scope = _scopeFactory.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var urun = new Urun
        {
            ParcaAdi = dto.ParcaAdi,
            UreticiFirma = dto.UreticiFirma,
            RafKodu = dto.RafKodu,
            Barkod = dto.Barkod,
            StokMiktari = dto.StokMiktari,
            AlisFiyati = dto.AlisFiyati,
            SatisFiyati = dto.SatisFiyati,
            KritikStok = dto.KritikStok,
            GuncellenmeTarihi = DateTime.UtcNow,
            UyumluMarkalar = new List<Marka>(),
            AlternatifKodlar = dto.AlternatifKodlar.Select(k => new ParcaBarkodKod
            {
                Kod = k.Kod,
                KodTipi = k.KodTipi
            }).ToList(),
            KategoriId = dto.KategoriId
        };

        foreach (var markaId in dto.SecilenMarkaIdleri)
        {
            var marka = await unitOfWork.Brands.GetByIdAsync(markaId);
            if (marka != null)
            {
                urun.UyumluMarkalar.Add(marka);
            }
        }

        try
        {
            await unitOfWork.Products.AddAsync(urun);
            await unitOfWork.SaveChangesAsync();
            return ServiceResult.Success("Ürün başarıyla kaydedildi.");
        }
        catch (Exception ex)
        {
            return ServiceResult.Error($"Kayıt işlemi sırasında bir veritabanı veya bağlantı hatası oluştu. Lütfen tekrar deneyin. Detay: {ex.Message}");
        }
    }

    public async Task<ServiceResult> UpdateProductAsync(int id, UrunKayitDto dto)
    {
        using var scope = _scopeFactory.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var urun = await unitOfWork.Products.GetByIdAsync(id);
        if (urun == null)
            return ServiceResult.Error("Ürün bulunamadı.");

        urun.ParcaAdi = dto.ParcaAdi;
        urun.UreticiFirma = dto.UreticiFirma;
        urun.RafKodu = dto.RafKodu;
        urun.Barkod = dto.Barkod;
        urun.StokMiktari = dto.StokMiktari;
        urun.AlisFiyati = dto.AlisFiyati;
        urun.SatisFiyati = dto.SatisFiyati;
        urun.KritikStok = dto.KritikStok;
        urun.KategoriId = dto.KategoriId;
        urun.GuncellenmeTarihi = DateTime.UtcNow;

        urun.UyumluMarkalar.Clear();
        foreach (var markaId in dto.SecilenMarkaIdleri)
        {
            var marka = await unitOfWork.Brands.GetByIdAsync(markaId);
            if (marka != null)
            {
                urun.UyumluMarkalar.Add(marka);
            }
        }

        urun.AlternatifKodlar.Clear();
        foreach (var kodDto in dto.AlternatifKodlar)
        {
            urun.AlternatifKodlar.Add(new ParcaBarkodKod
            {
                Kod = kodDto.Kod,
                KodTipi = kodDto.KodTipi
            });
        }

        try
        {
            unitOfWork.Products.Update(urun);
            await unitOfWork.SaveChangesAsync();
            return ServiceResult.Success("Ürün başarıyla güncellendi.");
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Error("Ürün başka bir işlem tarafından güncellendi. Lütfen tekrar deneyin.");
        }
        catch (Exception ex)
        {
            return ServiceResult.Error($"Güncelleme sırasında bir veritabanı veya bağlantı hatası oluştu. Detay: {ex.Message}");
        }
    }

    public async Task<ServiceResult> DeleteProductAsync(int id)
    {
        using var scope = _scopeFactory.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var urun = await unitOfWork.Products.GetByIdAsync(id);
        if (urun == null)
            return ServiceResult.Error("Ürün bulunamadı.");

        try
        {
            unitOfWork.Products.Delete(urun);
            await unitOfWork.SaveChangesAsync();
            return ServiceResult.Success("Ürün başarıyla silindi.");
        }
        catch (Exception ex)
        {
            return ServiceResult.Error($"Silme işlemi sırasında bir hata oluştu. Detay: {ex.Message}");
        }
    }

    public async Task<ServiceResult<DashboardIstatistikDto>> GetDashboardStatsAsync()
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<OtoYedekParca.Data.Context.AppDbContext>();
        
        var queryStats = await context.Urunler.AsNoTracking()
            .GroupBy(x => 1)
            .Select(g => new
            {
                CesitSayisi = g.Count(),
                ToplamStok = g.Sum(x => (int?)x.StokMiktari) ?? 0,
                KritikStok = g.Count(x => x.StokMiktari <= x.KritikStok)
            }).FirstOrDefaultAsync();

        var stats = new DashboardIstatistikDto
        {
            KayitliCesitSayisi = queryStats?.CesitSayisi ?? 0,
            ToplamStokAdedi = queryStats?.ToplamStok ?? 0,
            KritikStokSayisi = queryStats?.KritikStok ?? 0
        };
        
        return ServiceResult<DashboardIstatistikDto>.Success(stats);
    }

    public async Task<ServiceResult<IEnumerable<UrunKartDto>>> GetUpdatedProductsAsync(DateTime since)
    {
        using var scope = _scopeFactory.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var urunler = await unitOfWork.Products.GetUpdatedProductsAsync(since);
        var dtos = urunler.Select(MapToUrunKartDto);
        return ServiceResult<IEnumerable<UrunKartDto>>.Success(dtos);
    }

    public async Task<ServiceResult<IEnumerable<SatisRaporDto>>> GetSatisRaporuAsync(DateTime baslangic, DateTime bitis)
    {
        try
        {
            var localStart = baslangic.Kind == DateTimeKind.Utc ? baslangic.ToLocalTime() : baslangic;
            var localEnd = bitis.Kind == DateTimeKind.Utc ? bitis.ToLocalTime() : bitis;

            if (localStart.Date > localEnd.Date)
            {
                return ServiceResult<IEnumerable<SatisRaporDto>>.Error("Başlangıç tarihi bitiş tarihinden büyük olamaz.");
            }

            var startOfDayLocal = new DateTime(localStart.Year, localStart.Month, localStart.Day, 0, 0, 0, DateTimeKind.Local);
            var endOfDayLocal = new DateTime(localEnd.Year, localEnd.Month, localEnd.Day, 23, 59, 59, 999, DateTimeKind.Local).AddTicks(9999);

            var utcBaslangic = startOfDayLocal.ToUniversalTime();
            var utcBitis = endOfDayLocal.ToUniversalTime();

            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<OtoYedekParca.Data.Context.AppDbContext>();

            var rapor = await context.StokHareketleri
                .AsNoTracking()
                .Where(sh => sh.HareketTipi == HareketTipi.Satis
                          && sh.IslemTarihi >= utcBaslangic
                          && sh.IslemTarihi <= utcBitis
                          && sh.Urun != null)
                .GroupBy(sh => new
                {
                    sh.UrunId,
                    sh.Urun!.ParcaAdi,
                    sh.Urun.UreticiFirma,
                    sh.Urun.Barkod
                })
                .Select(g => new SatisRaporDto
                {
                    UrunId = g.Key.UrunId,
                    ParcaAdi = g.Key.ParcaAdi,
                    UreticiFirma = g.Key.UreticiFirma,
                    Barkod = g.Key.Barkod,
                    ToplamSatilanAdet = g.Sum(x => x.Adet)
                })
                .OrderByDescending(r => r.ToplamSatilanAdet)
                .ThenBy(r => r.ParcaAdi)
                .ToListAsync();

            return ServiceResult<IEnumerable<SatisRaporDto>>.Success(rapor);
        }
        catch (Exception ex)
        {
            return ServiceResult<IEnumerable<SatisRaporDto>>.Error($"Satış raporu alınırken bir hata oluştu. Detay: {ex.Message}");
        }
    }

    private UrunKartDto MapToUrunKartDto(Urun u)
    {
        return new UrunKartDto
        {
            Id = u.Id,
            ParcaAdi = u.ParcaAdi,
            UreticiFirma = u.UreticiFirma,
            RafKodu = u.RafKodu,
            Barkod = u.Barkod,
            StokMiktari = u.StokMiktari,
            SatisFiyati = u.SatisFiyati,
            KritikStok = u.KritikStok,
            KategoriId = u.KategoriId,
            KategoriAd = u.Kategori?.Ad,
            UyumluMarkaAdlari = u.UyumluMarkalar?.Select(m => m.Ad).ToList() ?? new List<string>(),
            AlternatifKodListesi = u.AlternatifKodlar?.Select(a => $"{a.KodTipi}: {a.Kod}").ToList() ?? new List<string>(),
            OEMKodlari = u.AlternatifKodlar?.Select(a => a.Kod).ToList() ?? new List<string>()
        };
    }
}
