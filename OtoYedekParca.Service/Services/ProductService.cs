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

    public async Task<ServiceResult<int>> DecreaseStockAsync(int urunId, int adet = 1)
    {
        if (adet <= 0)
            return new ServiceResult<int> { IsSuccess = false, Data = -1, Message = "Düşülecek stok adedi 0'dan büyük olmalıdır." };

        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<OtoYedekParca.Data.Context.AppDbContext>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        context.ChangeTracker.Clear();
        var urun = await unitOfWork.Products.GetByIdAsync(urunId);
        if (urun == null)
            return new ServiceResult<int> { IsSuccess = false, Data = -1, Message = "Ürün bulunamadı." };

        if (urun.StokMiktari < adet)
        {
            return new ServiceResult<int>
            {
                IsSuccess = false,
                Data = urun.StokMiktari,
                Message = $"Yetersiz stok! (Veritabanındaki güncel stok: {urun.StokMiktari} adet)"
            };
        }

        try
        {
            var yeniStok = urun.StokMiktari - adet;
            var stokHareketi = new StokHareketi
            {
                UrunId = urun.Id,
                HareketTipi = HareketTipi.Satis,
                Adet = adet,
                BirimSatisFiyati = urun.SatisFiyati,
                IslemTarihi = DateTime.UtcNow
            };

            await context.StokHareketleri.AddAsync(stokHareketi);
            await unitOfWork.Products.UpdateStockAsync(urunId, yeniStok);
            return ServiceResult<int>.Success(yeniStok, "Stok başarıyla düşüldü.");
        }
        catch (Exception)
        {
            context.ChangeTracker.Clear();
            var guncelStok = await context.Urunler
                .AsNoTracking()
                .Where(u => u.Id == urunId)
                .Select(u => (int?)u.StokMiktari)
                .FirstOrDefaultAsync();

            return new ServiceResult<int>
            {
                IsSuccess = false,
                Data = guncelStok ?? -1,
                Message = guncelStok.HasValue
                    ? $"Bu ürün aynı anda başka bir bilgisayardan güncellendi. Güncel stok ({guncelStok.Value} adet) ekrana eşitlendi, lütfen işlemi kontrol edip tekrar deneyin."
                    : "Ürün başka bir terminalden güncellendi veya silindi, lütfen listeyi yenileyin."
            };
        }
    }

    public async Task<ServiceResult<int>> IncreaseStockAsync(int urunId, int adet = 1)
    {
        if (adet <= 0)
            return new ServiceResult<int> { IsSuccess = false, Data = -1, Message = "Artırılacak stok adedi 0'dan büyük olmalıdır." };

        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<OtoYedekParca.Data.Context.AppDbContext>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        context.ChangeTracker.Clear();
        var urun = await unitOfWork.Products.GetByIdAsync(urunId);
        if (urun == null)
            return new ServiceResult<int> { IsSuccess = false, Data = -1, Message = "Ürün bulunamadı." };

        try
        {
            var yeniStok = urun.StokMiktari + adet;
            var stokHareketi = new StokHareketi
            {
                UrunId = urun.Id,
                HareketTipi = HareketTipi.Giris,
                Adet = adet,
                BirimSatisFiyati = urun.SatisFiyati,
                IslemTarihi = DateTime.UtcNow
            };

            await context.StokHareketleri.AddAsync(stokHareketi);
            await unitOfWork.Products.UpdateStockAsync(urunId, yeniStok);
            return ServiceResult<int>.Success(yeniStok, "Stok başarıyla artırıldı.");
        }
        catch (Exception)
        {
            context.ChangeTracker.Clear();
            var guncelStok = await context.Urunler
                .AsNoTracking()
                .Where(u => u.Id == urunId)
                .Select(u => (int?)u.StokMiktari)
                .FirstOrDefaultAsync();

            return new ServiceResult<int>
            {
                IsSuccess = false,
                Data = guncelStok ?? -1,
                Message = guncelStok.HasValue
                    ? $"Bu ürün aynı anda başka bir bilgisayardan güncellendi. Güncel stok ({guncelStok.Value} adet) ekrana eşitlendi, lütfen işlemi kontrol edip tekrar deneyin."
                    : "Ürün başka bir terminalden güncellendi veya silindi, lütfen listeyi yenileyin."
            };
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
        var context = scope.ServiceProvider.GetRequiredService<OtoYedekParca.Data.Context.AppDbContext>();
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

            if (dto.StokMiktari > 0)
            {
                await context.StokHareketleri.AddAsync(new StokHareketi
                {
                    Urun = urun,
                    HareketTipi = HareketTipi.Giris,
                    Adet = dto.StokMiktari,
                    BirimSatisFiyati = dto.SatisFiyati,
                    IslemTarihi = DateTime.UtcNow
                });
            }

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

    public async Task<ServiceResult<IEnumerable<SatisRaporDto>>> GetSatisRaporuAsync(DateTime baslangic, DateTime bitis, HareketTipi hareketTipi = HareketTipi.Satis)
    {
        try
        {
            if (!TryGetUtcDateRange(baslangic, bitis, out var utcBaslangic, out var utcBitis))
            {
                return ServiceResult<IEnumerable<SatisRaporDto>>.Error("Başlangıç tarihi bitiş tarihinden büyük olamaz.");
            }

            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<OtoYedekParca.Data.Context.AppDbContext>();

            var rapor = await context.StokHareketleri
                .AsNoTracking()
                .Where(sh => sh.HareketTipi == hareketTipi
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

    private static string EscapeLikePattern(string value)
    {
        return value
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_");
    }

    public async Task<ServiceResult<BarkodIslemSonucDto>> ProcessBarcodeScanAsync(string barcode, bool isDirectSale)
    {
        if (string.IsNullOrWhiteSpace(barcode))
            return ServiceResult<BarkodIslemSonucDto>.Error("Barkod boş olamaz.");

        var trimmed = barcode.Trim();
        var cleanInput = trimmed.Replace(" ", "").Replace("-", "");
        var exactLike = EscapeLikePattern(trimmed);
        var cleanLike = EscapeLikePattern(cleanInput);

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<OtoYedekParca.Data.Context.AppDbContext>();

            // 1. Önce ürünün ana Barkod alanında ara (veritabanı ILIKE + boşluk/tire temizli eşleşme)
            var eslesenler = await context.Urunler
                .AsNoTracking()
                .AsSplitQuery()
                .Include(u => u.AlternatifKodlar)
                .Include(u => u.UyumluMarkalar)
                .Include(u => u.Kategori)
                .Where(u => u.Barkod != null &&
                            (EF.Functions.ILike(u.Barkod, exactLike, "\\") ||
                             EF.Functions.ILike(u.Barkod.Replace(" ", "").Replace("-", ""), cleanLike, "\\")))
                .ToListAsync();

            // 2. Bulunamazsa alternatif kodlar (ParcaBarkodKodlari) içinde ara
            if (eslesenler.Count == 0)
            {
                eslesenler = await context.Urunler
                    .AsNoTracking()
                    .AsSplitQuery()
                    .Include(u => u.AlternatifKodlar)
                    .Include(u => u.UyumluMarkalar)
                    .Include(u => u.Kategori)
                    .Where(u => u.AlternatifKodlar.Any(a => a.Kod != null &&
                                (EF.Functions.ILike(a.Kod, exactLike, "\\") ||
                                 EF.Functions.ILike(a.Kod.Replace(" ", "").Replace("-", ""), cleanLike, "\\"))))
                    .ToListAsync();
            }

            if (eslesenler.Count == 0)
                return ServiceResult<BarkodIslemSonucDto>.Error($"Barkod bulunamadı: {trimmed}");

            if (eslesenler.Count > 1)
            {
                var dtos = eslesenler.Select(MapToUrunKartDto).ToList();
                return ServiceResult<BarkodIslemSonucDto>.Success(new BarkodIslemSonucDto
                {
                    TekilUrunSatildi = false,
                    CokluEslesme = true,
                    EslesenUrunler = dtos
                }, $"'{trimmed}' koduna ait {dtos.Count} farklı ürün bulundu. Lütfen listeden seçin.");
            }

            var urun = eslesenler[0];
            if (isDirectSale)
            {
                var decreaseResult = await DecreaseStockAsync(urun.Id, 1);
                if (!decreaseResult.IsSuccess)
                {
                    BarkodIslemSonucDto? hataData = null;
                    if (decreaseResult.Data >= 0)
                    {
                        urun.StokMiktari = decreaseResult.Data;
                        var guncelDto = MapToUrunKartDto(urun);
                        hataData = new BarkodIslemSonucDto
                        {
                            TekilUrunSatildi = false,
                            CokluEslesme = false,
                            IslemGorenUrun = guncelDto,
                            EslesenUrunler = new List<UrunKartDto> { guncelDto }
                        };
                    }

                    return new ServiceResult<BarkodIslemSonucDto>
                    {
                        IsSuccess = false,
                        Data = hataData,
                        Message = $"{urun.ParcaAdi}: {decreaseResult.Message}"
                    };
                }

                urun.StokMiktari = decreaseResult.Data;
                var dto = MapToUrunKartDto(urun);
                return ServiceResult<BarkodIslemSonucDto>.Success(new BarkodIslemSonucDto
                {
                    TekilUrunSatildi = true,
                    CokluEslesme = false,
                    IslemGorenUrun = dto,
                    EslesenUrunler = new List<UrunKartDto> { dto }
                }, $"✓ {dto.ParcaAdi} - 1 Adet Satıldı (Kalan Stok: {dto.StokMiktari})");
            }
            else
            {
                var dto = MapToUrunKartDto(urun);
                return ServiceResult<BarkodIslemSonucDto>.Success(new BarkodIslemSonucDto
                {
                    TekilUrunSatildi = false,
                    CokluEslesme = false,
                    IslemGorenUrun = dto,
                    EslesenUrunler = new List<UrunKartDto> { dto }
                }, "Ürün bulundu.");
            }
        }
        catch (Exception ex)
        {
            return ServiceResult<BarkodIslemSonucDto>.Error($"Barkod işlemi sırasında bağlantı veya veritabanı hatası oluştu. Detay: {ex.Message}");
        }
    }

    public async Task<ServiceResult<UrunKartDto>> UndoLastBarcodeSaleAsync(int urunId)
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<OtoYedekParca.Data.Context.AppDbContext>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var urun = await unitOfWork.Products.GetByIdAsync(urunId);
        if (urun == null)
            return ServiceResult<UrunKartDto>.Error("Ürün bulunamadı.");

        var sinir = DateTime.UtcNow.AddMinutes(-2);
        var sonHareket = await context.StokHareketleri
            .Where(sh => sh.UrunId == urunId && sh.HareketTipi == HareketTipi.Satis && sh.IslemTarihi >= sinir)
            .OrderByDescending(sh => sh.IslemTarihi)
            .ThenByDescending(sh => sh.Id)
            .FirstOrDefaultAsync();

        if (sonHareket == null)
            return ServiceResult<UrunKartDto>.Error("Bu ürüne ait son 2 dakika içinde geri alınabilecek bir satış kaydı bulunamadı.");

        try
        {
            if (sonHareket.Adet > 1)
                sonHareket.Adet -= 1;
            else
                context.StokHareketleri.Remove(sonHareket);

            await unitOfWork.Products.UpdateStockAsync(urunId, urun.StokMiktari + 1);
            var dto = MapToUrunKartDto(urun);
            return ServiceResult<UrunKartDto>.Success(dto, $"↩ {dto.ParcaAdi} satışı geri alındı (Yeni Stok: {dto.StokMiktari})");
        }
        catch (Exception)
        {
            return ServiceResult<UrunKartDto>.Error("Geri alma işlemi sırasında ürün başka bir terminalden güncellendi, lütfen listeyi yenileyin.");
        }
    }

    public async Task<ServiceResult> CancelStockMovementAsync(int urunId, DateTime baslangicTarihi, DateTime bitisTarihi, HareketTipi hareketTipi)
    {
        if (hareketTipi != HareketTipi.Satis && hareketTipi != HareketTipi.Giris)
            return ServiceResult.Error("Geçersiz işlem türü.");

        if (!TryGetUtcDateRange(baslangicTarihi, bitisTarihi, out var utcBaslangic, out var utcBitis))
            return ServiceResult.Error("Başlangıç tarihi bitiş tarihinden büyük olamaz.");

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<OtoYedekParca.Data.Context.AppDbContext>();
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

            context.ChangeTracker.Clear();
            var urun = await unitOfWork.Products.GetByIdAsync(urunId);
            if (urun == null)
                return ServiceResult.Error("Ürün bulunamadı.");

            if (hareketTipi == HareketTipi.Giris && urun.StokMiktari <= 0)
                return ServiceResult.Error("Stok 0 olduğu için giriş iptal edilemez.");

            var sonHareket = await context.StokHareketleri
                .Where(sh => sh.UrunId == urunId
                          && sh.HareketTipi == hareketTipi
                          && sh.IslemTarihi >= utcBaslangic
                          && sh.IslemTarihi <= utcBitis)
                .OrderByDescending(sh => sh.IslemTarihi)
                .ThenByDescending(sh => sh.Id)
                .FirstOrDefaultAsync();

            if (sonHareket == null)
                return ServiceResult.Error("Seçilen tarih aralığında iptal edilebilecek bir hareket kaydı bulunamadı.");

            if (sonHareket.Adet > 1)
                sonHareket.Adet -= 1;
            else
                context.StokHareketleri.Remove(sonHareket);

            var yeniStok = hareketTipi == HareketTipi.Satis
                ? urun.StokMiktari + 1
                : urun.StokMiktari - 1;

            await unitOfWork.Products.UpdateStockAsync(urunId, yeniStok);
            return ServiceResult.Success("İşlem başarıyla iptal edildi ve stok güncellendi.");
        }
        catch (Exception)
        {
            return ServiceResult.Error("İşlem iptal edilirken ürün başka bir terminalden güncellendi, lütfen raporu yenileyip tekrar deneyin.");
        }
    }

    private static bool TryGetUtcDateRange(DateTime baslangic, DateTime bitis, out DateTime utcBaslangic, out DateTime utcBitis)
    {
        var localStart = baslangic.Kind == DateTimeKind.Utc ? baslangic.ToLocalTime() : baslangic;
        var localEnd = bitis.Kind == DateTimeKind.Utc ? bitis.ToLocalTime() : bitis;

        if (localStart.Date > localEnd.Date)
        {
            utcBaslangic = default;
            utcBitis = default;
            return false;
        }

        var startOfDayLocal = new DateTime(localStart.Year, localStart.Month, localStart.Day, 0, 0, 0, DateTimeKind.Local);
        var endOfDayLocal = new DateTime(localEnd.Year, localEnd.Month, localEnd.Day, 23, 59, 59, 999, DateTimeKind.Local).AddTicks(9999);

        utcBaslangic = startOfDayLocal.ToUniversalTime();
        utcBitis = endOfDayLocal.ToUniversalTime();
        return true;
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
            UyumluMarkaIdleri = u.UyumluMarkalar?.Select(m => m.Id).ToList() ?? new List<int>(),
            UyumluMarkaAdlari = u.UyumluMarkalar?.Select(m => m.Ad).ToList() ?? new List<string>(),
            AlternatifKodListesi = u.AlternatifKodlar?.Select(a => $"{a.KodTipi}: {a.Kod}").ToList() ?? new List<string>(),
            OEMKodlari = u.AlternatifKodlar?.Select(a => a.Kod).ToList() ?? new List<string>()
        };
    }
}
