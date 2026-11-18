using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using System.IO;
using OtoYedekParca.Core.DTOs;
using OtoYedekParca.Core.Helpers;
using OtoYedekParca.Service.Interfaces;
using OtoYedekParca.UI.Services;
using System.Windows;
using OtoYedekParca.UI.Views;
using Microsoft.EntityFrameworkCore;

namespace OtoYedekParca.UI.ViewModels;

public partial class MarkaCardItem : ObservableObject
{
    public int? MarkaId { get; set; }
    public string Baslik { get; set; } = string.Empty;
    public string AltMetin { get; set; } = string.Empty;

    [ObservableProperty]
    private int _urunAdedi;

    public string Ikon { get; set; } = "🚗";
    public string? LogoPath { get; set; }
    public string? ResolvedLogoPath { get; set; }
    public bool HasLogo => !string.IsNullOrEmpty(ResolvedLogoPath);
    public bool IsTumParcalar { get; set; }
    public bool IsDigerMarkalar { get; set; }
}

public partial class MarkalarViewModel : ObservableObject, INavigationAware
{
    private readonly IBrandService _brandService;
    private readonly IProductService _productService;
    private readonly INavigationService _navigationService;
    private readonly IServiceProvider _serviceProvider;
    private readonly IBackupService _backupService;
    private readonly IDatabaseNotificationService _notificationService;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly MainViewModel _mainViewModel;

    private static readonly ConcurrentDictionary<string, string?> _logoPathCache = new(StringComparer.OrdinalIgnoreCase);
    private static List<MarkaCardItem>? _cachedAllCards = null;
    private List<MarkaCardItem> _allCards = new();
    private bool _hasLoadedOnce;

    public static void InvalidateCache()
    {
        _cachedAllCards = null;
    }

    public void OnNavigatedTo()
    {
        if (_hasLoadedOnce && _cachedAllCards == null && !IsRefreshing)
        {
            _ = LoadMarkalarAsync();
        }
    }

    [ObservableProperty]
    private string _markaFiltre = string.Empty;

    [ObservableProperty]
    private ObservableCollection<MarkaCardItem> _markalar = new();

    [ObservableProperty]
    private int _kayitliCesitSayisi;

    [ObservableProperty]
    private int _toplamStokAdedi;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GorunenStokDegeri))]
    private decimal _toplamStokMaliyeti;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GorunenStokDegeri))]
    private bool _isStokDegeriGizli = true;

    public string GorunenStokDegeri => IsStokDegeriGizli ? "•••••• ₺" : $"{ToplamStokMaliyeti:N2} ₺";

    [ObservableProperty]
    private bool _isRefreshing;

    [ObservableProperty]
    private bool _isBackingUp;

    [RelayCommand]
    private void ToggleStokDegeriGizlilik()
    {
        IsStokDegeriGizli = !IsStokDegeriGizli;
    }

    [RelayCommand]
    private void MarkaFiltreTemizle()
    {
        MarkaFiltre = string.Empty;
    }

    public MarkalarViewModel(
        IBrandService brandService, 
        IProductService productService, 
        INavigationService navigationService,
        IServiceProvider serviceProvider,
        IBackupService backupService,
        IDatabaseNotificationService notificationService,
        IServiceScopeFactory scopeFactory,
        MainViewModel mainViewModel)
    {
        _brandService = brandService;
        _productService = productService;
        _navigationService = navigationService;
        _serviceProvider = serviceProvider;
        _backupService = backupService;
        _notificationService = notificationService;
        _scopeFactory = scopeFactory ?? serviceProvider.GetRequiredService<IServiceScopeFactory>();
        _mainViewModel = mainViewModel;
        
        _notificationService.OnVeriDegisti += NotificationService_OnVeriDegisti;
    }

    private async void NotificationService_OnVeriDegisti(object? sender, string e)
    {
        try
        {
            if (_navigationService.CurrentView is not MarkalarView)
            {
                _cachedAllCards = null;
                return;
            }

            var data = await Task.Run(async () => {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<OtoYedekParca.Data.Context.AppDbContext>();

                var parcaSayilari = await context.Markalar
                    .AsNoTracking()
                    .Select(m => new { MarkaId = m.Id, Count = m.Urunler.Count })
                    .ToDictionaryAsync(x => x.MarkaId, x => x.Count);

                var istatistik = await context.Urunler
                    .AsNoTracking()
                    .GroupBy(x => 1)
                    .Select(g => new {
                        Cesit = g.Count(),
                        Toplam = g.Sum(x => (int?)x.StokMiktari) ?? 0,
                        Maliyet = g.Sum(x => (decimal?)(x.StokMiktari * x.AlisFiyati)) ?? 0
                    }).FirstOrDefaultAsync();

                bool isMarkaEvent = string.Equals(e, "marka", StringComparison.OrdinalIgnoreCase);
                List<MarkaUrunAdetDto>? brandsDto = null;

                if (isMarkaEvent || _allCards.Count == 0 || parcaSayilari.Count != _allCards.Count(c => c.MarkaId.HasValue))
                {
                    var tumMarkalar = await context.Markalar.AsNoTracking().ToListAsync();
                    brandsDto = tumMarkalar.Select(m => new MarkaUrunAdetDto
                    {
                        MarkaId = m.Id,
                        MarkaAdi = m.Ad,
                        LogoPath = m.LogoYolu,
                        UrunAdedi = parcaSayilari.TryGetValue(m.Id, out int count) ? count : 0
                    }).ToList();
                }

                return new { ParcaSayilari = parcaSayilari, Istatistik = istatistik, BrandsDto = brandsDto };
            });

            if (_navigationService.CurrentView is not MarkalarView)
            {
                _cachedAllCards = null;
                return;
            }

            var toplamCesit = data.Istatistik?.Cesit ?? 0;
            var toplamAdet = data.Istatistik?.Toplam ?? 0;
            var toplamMaliyet = data.Istatistik?.Maliyet ?? 0;

            if (data.BrandsDto != null)
            {
                var hazirListe = BuildCardList(data.BrandsDto, toplamCesit);
                _cachedAllCards = hazirListe;

                void ApplyRebuild()
                {
                    KayitliCesitSayisi = toplamCesit;
                    ToplamStokAdedi = toplamAdet;
                    ToplamStokMaliyeti = toplamMaliyet;
                    if (_mainViewModel != null) _mainViewModel.ToplamMaliyet = toplamMaliyet;
                    _allCards = hazirListe;
                    Markalar = new ObservableCollection<MarkaCardItem>(GetFilteredCards());
                }

                if (Application.Current?.Dispatcher != null)
                    Application.Current.Dispatcher.Invoke(ApplyRebuild);
                else
                    ApplyRebuild();
            }
            else
            {
                void ApplyInPlaceUpdate()
                {
                    KayitliCesitSayisi = toplamCesit;
                    ToplamStokAdedi = toplamAdet;
                    ToplamStokMaliyeti = toplamMaliyet;
                    if (_mainViewModel != null) _mainViewModel.ToplamMaliyet = toplamMaliyet;

                    foreach (var card in _allCards)
                    {
                        if (card.IsTumParcalar)
                        {
                            card.UrunAdedi = toplamCesit;
                        }
                        else if (card.MarkaId.HasValue)
                        {
                            card.UrunAdedi = data.ParcaSayilari.TryGetValue(card.MarkaId.Value, out int count) ? count : 0;
                        }
                    }

                    _cachedAllCards = _allCards;
                }

                if (Application.Current?.Dispatcher != null)
                    Application.Current.Dispatcher.Invoke(ApplyInPlaceUpdate);
                else
                    ApplyInPlaceUpdate();
            }
        }
        catch
        {
            
        }
    }

    [RelayCommand]
    private async Task YedekAlAsync()
    {
        if (IsBackingUp) return;

        IsBackingUp = true;
        try
        {
            var saveDialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "JSON Yedek Dosyası (*.json)|*.json",
                FileName = $"OtoYedek_{DateTime.Now:yyyyMMdd_HHmm}.json"
            };
            
            if (saveDialog.ShowDialog() == true)
            {
                var result = await _backupService.BackupDatabaseAsync(saveDialog.FileName);
                if (result.IsSuccess)
                {
                    MessageBox.Show($"Veritabanı yedeğiniz başarıyla kaydedildi!\n\n(Dosya: {result.Data})", "Yedekleme Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show(result.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
        finally
        {
            IsBackingUp = false;
        }
    }

    [RelayCommand]
    private async Task YedektenDonAsync()
    {
        if (IsBackingUp) return;

        var openDialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "JSON Yedek Dosyası (*.json)|*.json",
            Title = "Yedek Dosyasını Seçin"
        };

        if (openDialog.ShowDialog() == true)
        {
            var confirm = MessageBox.Show(
                "Dikkat! Mevcut tüm stok verileri silinip, seçtiğiniz yedek dosyası yüklenecektir. Emin misiniz?",
                "Yedekten Dönme Onayı",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (confirm == MessageBoxResult.Yes)
            {
                IsBackingUp = true;
                try
                {
                    var result = await _backupService.RestoreDatabaseAsync(openDialog.FileName);
                    if (result.IsSuccess)
                    {
                        MessageBox.Show(result.Message, "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                        _cachedAllCards = null;
                        await LoadMarkalarAsync();
                    }
                    else
                    {
                        MessageBox.Show(result.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                finally
                {
                    IsBackingUp = false;
                }
            }
        }
    }

    public async Task LoadMarkalarAsync()
    {
        if (_cachedAllCards != null && _cachedAllCards.Any())
        {
            _allCards = _cachedAllCards;
            ApplyFilter();
            return;
        }

        IsRefreshing = true;
        if (_mainViewModel != null)
        {
            _mainViewModel.IsLoading = true;
            _mainViewModel.LoadingMessage = "Katalog yükleniyor...";
        }

        try
        {
            var data = await Task.Run(async () => {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<OtoYedekParca.Data.Context.AppDbContext>();

                // 1. Marka sayılarını tek sorguda çek
                var parcaSayilari = await context.Markalar
                    .AsNoTracking()
                    .Select(m => new { MarkaId = m.Id, Count = m.Urunler.Count })
                    .ToDictionaryAsync(x => x.MarkaId, x => x.Count);

                // 2. Üst dashboard istatistiklerini tek sorguda çek
                var istatistik = await context.Urunler
                    .AsNoTracking()
                    .GroupBy(x => 1)
                    .Select(g => new {
                        Cesit = g.Count(),
                        Toplam = g.Sum(x => (int?)x.StokMiktari) ?? 0,
                        Maliyet = g.Sum(x => (decimal?)(x.StokMiktari * x.AlisFiyati)) ?? 0
                    }).FirstOrDefaultAsync();

                // 3. Marka listesini RAM'de eksiksiz olarak oluştur
                var tumMarkalar = await context.Markalar.AsNoTracking().ToListAsync();
                
                var brandsDto = tumMarkalar.Select(m => new MarkaUrunAdetDto
                {
                    MarkaId = m.Id,
                    MarkaAdi = m.Ad,
                    LogoPath = m.LogoYolu,
                    UrunAdedi = parcaSayilari.TryGetValue(m.Id, out int count) ? count : 0
                }).ToList();

                return new { ParcaSayilari = parcaSayilari, Istatistik = istatistik, BrandsDto = brandsDto };
            });

            var hazirListe = BuildCardList(data.BrandsDto, data.Istatistik?.Cesit ?? 0);
            _cachedAllCards = hazirListe;
            _hasLoadedOnce = true;

            // 4. UI'a TEK SEFERDE ata (Sayarak gelme olayını bitiren adım)
            if (Application.Current?.Dispatcher != null)
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    KayitliCesitSayisi = data.Istatistik?.Cesit ?? 0;
                    ToplamStokAdedi = data.Istatistik?.Toplam ?? 0;
                    ToplamStokMaliyeti = data.Istatistik?.Maliyet ?? 0;
                    if (_mainViewModel != null) _mainViewModel.ToplamMaliyet = data.Istatistik?.Maliyet ?? 0;
                    _allCards = hazirListe;
                    Markalar = new ObservableCollection<MarkaCardItem>(GetFilteredCards());
                });
            }
            else
            {
                KayitliCesitSayisi = data.Istatistik?.Cesit ?? 0;
                ToplamStokAdedi = data.Istatistik?.Toplam ?? 0;
                ToplamStokMaliyeti = data.Istatistik?.Maliyet ?? 0;
                if (_mainViewModel != null) _mainViewModel.ToplamMaliyet = data.Istatistik?.Maliyet ?? 0;
                _allCards = hazirListe;
                Markalar = new ObservableCollection<MarkaCardItem>(GetFilteredCards());
            }
        }
        finally
        {
            IsRefreshing = false;
            if (_mainViewModel != null) _mainViewModel.IsLoading = false;
        }
    }

    private List<MarkaCardItem> BuildCardList(IEnumerable<MarkaUrunAdetDto>? brands, int toplamParca)
    {
        var cardList = new List<MarkaCardItem>();

        // 1. "Tüm Parçalar" Özel Kartı (En başta 1. sırada)
        cardList.Add(new MarkaCardItem
        {
            MarkaId = null,
            Baslik = "Tüm Parçalar",
            AltMetin = "Genel Stok",
            UrunAdedi = toplamParca,
            Ikon = "📦",
            IsTumParcalar = true,
            IsDigerMarkalar = false
        });

        if (brands != null)
        {
            // "Diğer" markasını sona ayırıyoruz
            var digerBrand = brands.FirstOrDefault(x => x.MarkaAdi.Equals("Diğer", StringComparison.OrdinalIgnoreCase));
            
            var regularBrands = brands
                .Where(x => !x.MarkaAdi.Equals("Diğer", StringComparison.OrdinalIgnoreCase))
                .OrderBy(x => x.MarkaAdi)
                .ToList();

            foreach (var b in regularBrands)
            {
                var resolvedLogo = ResolveBrandLogo(b.LogoPath, b.MarkaAdi);
                cardList.Add(new MarkaCardItem
                {
                    MarkaId = b.MarkaId,
                    Baslik = b.MarkaAdi,
                    UrunAdedi = b.UrunAdedi,
                    Ikon = "🚗",
                    LogoPath = b.LogoPath,
                    ResolvedLogoPath = resolvedLogo,
                    IsTumParcalar = false,
                    IsDigerMarkalar = false
                });
            }

            // 3. "Diğer Markalar (+)" Kartı (Listenin en sonunda)
            var digerLogo = ResolveBrandLogo(digerBrand?.LogoPath, "other");
            cardList.Add(new MarkaCardItem
            {
                MarkaId = digerBrand?.MarkaId,
                Baslik = "Diğer Markalar",
                AltMetin = "Nadir / Özel",
                UrunAdedi = digerBrand?.UrunAdedi ?? 0,
                Ikon = "➕",
                LogoPath = digerBrand?.LogoPath,
                ResolvedLogoPath = digerLogo,
                IsTumParcalar = false,
                IsDigerMarkalar = true
            });
        }

        return cardList;
    }

    private System.Threading.CancellationTokenSource? _searchCts;

    partial void OnMarkaFiltreChanged(string value)
    {
        _searchCts?.Cancel();
        _searchCts?.Dispose();
        _searchCts = new System.Threading.CancellationTokenSource();
        var token = _searchCts.Token;

        Task.Run(async () =>
        {
            try
            {
                await Task.Delay(300, token);
                if (!token.IsCancellationRequested)
                {
                    ApplyFilter();
                }
            }
            catch (OperationCanceledException)
            {
                // Ignored
            }
        }, token);
    }

    private IEnumerable<MarkaCardItem> GetFilteredCards()
    {
        var tokens = SearchHelper.Tokenize(MarkaFiltre);
        if (tokens.Length == 0)
            return _allCards;

        return _allCards.Where(c =>
            c.IsTumParcalar ||
            SearchHelper.MatchesAllTokens($"{c.Baslik} {c.AltMetin}", tokens));
    }

    private void ApplyFilter()
    {
        if (Application.Current?.Dispatcher != null)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                Markalar = new ObservableCollection<MarkaCardItem>(GetFilteredCards());
            });
        }
        else
        {
            Markalar = new ObservableCollection<MarkaCardItem>(GetFilteredCards());
        }
    }

    private static string? ResolveBrandLogo(string? explicitLogoPath, string markaAdi)
    {
        var cacheKey = $"{explicitLogoPath ?? string.Empty}|{markaAdi}";
        return _logoPathCache.GetOrAdd(cacheKey, _ =>
        {
            var candidatePaths = new List<string>();

            if (!string.IsNullOrWhiteSpace(explicitLogoPath))
            {
                candidatePaths.Add(explicitLogoPath.Trim());
            }

            var clean = markaAdi.Trim().ToLowerInvariant();
            candidatePaths.Add($"Assets/Logos/{clean}.png");
            candidatePaths.Add($"Assets/Logos/{clean.Replace(" ", "").Replace("-", "")}.png");

            foreach (var relPath in candidatePaths)
            {
                var normalized = relPath.Replace('/', Path.DirectorySeparatorChar);

                var p1 = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, normalized);
                if (File.Exists(p1)) return p1;

                var p2 = Path.Combine(Environment.CurrentDirectory, normalized);
                if (File.Exists(p2)) return p2;

                try
                {
                    var p3 = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", normalized));
                    if (File.Exists(p3)) return p3;
                }
                catch { }
            }

            return null;
        });
    }

    [RelayCommand]
    private async Task CardSec(MarkaCardItem card)
    {
        if (card == null) return;

        if (card.IsTumParcalar)
        {
            await _navigationService.NavigateToAsync<ParcaListeViewModel>(async vm =>
            {
                await vm.InitializeTumParcalar();
            });
        }
        else if (card.IsDigerMarkalar)
        {
            await _navigationService.NavigateToAsync<ParcaListeViewModel>(async vm =>
            {
                if (card.MarkaId.HasValue)
                {
                    await vm.InitializeMarka(card.MarkaId.Value, "Diğer Markalar");
                }
                else
                {
                    await vm.InitializeArama("Diğer");
                }
            });
        }
        else if (card.MarkaId.HasValue)
        {
            await _navigationService.NavigateToAsync<ParcaListeViewModel>(async vm =>
            {
                await vm.InitializeMarka(card.MarkaId.Value, card.Baslik);
            });
        }
    }

    [RelayCommand]
    private async Task MarkaSec(MarkaCardItem card) => await CardSec(card);

    [RelayCommand]
    private async Task YeniMarkaEkle()
    {
        var window = _serviceProvider.GetRequiredService<YeniMarkaWindow>();
        if (window.ShowDialog() == true)
        {
            _cachedAllCards = null;
            await LoadMarkalarAsync();
        }
    }

    [RelayCommand]
    private async Task EditMarka(MarkaCardItem card)
    {
        if (card == null || !card.MarkaId.HasValue || card.IsTumParcalar || card.IsDigerMarkalar)
            return;

        var window = _serviceProvider.GetRequiredService<YeniMarkaWindow>();
        window.SetEditMode(card.MarkaId.Value, card.Baslik);
        if (window.ShowDialog() == true)
        {
            _cachedAllCards = null;
            await LoadMarkalarAsync();
        }
    }

    [RelayCommand]
    public async Task YenileAsync()
    {
        _cachedAllCards = null;
        await LoadMarkalarAsync();
    }

    [RelayCommand]
    private async Task DeleteMarka(MarkaCardItem card)
    {
        if (card == null || !card.MarkaId.HasValue || card.IsTumParcalar || card.IsDigerMarkalar)
            return;

        // 1. Kontrol: Eğer markanın ürün adedi > 0 ise silmeye izin verme ve uyarı göster
        if (card.UrunAdedi > 0)
        {
            MessageBox.Show(
                "Bu markaya ait parçalar bulunmaktadır. Parçaları silmeden veya markasını değiştirmeden markayı silemezsiniz!", 
                "Silme Engellendi", 
                MessageBoxButton.OK, 
                MessageBoxImage.Warning);
            return;
        }

        // 2. Eğer ürün adedi 0 ise onay penceresi aç
        MessageBoxResult result = MessageBox.Show(
            $"'{card.Baslik}' markasını sistemden silmek istediğinize emin misiniz?", 
            "Marka Silme Onayı", 
            MessageBoxButton.YesNo, 
            MessageBoxImage.Question);

        // 3. Yanıt 'Yes' ise BrandService.DeleteBrandAsync ile veritabanından sil ve listeyi anlık yenile
        if (result == MessageBoxResult.Yes)
        {
            var deleteResult = await _brandService.DeleteBrandAsync(card.MarkaId.Value);
            if (deleteResult.IsSuccess)
            {
                MessageBox.Show($"'{card.Baslik}' markası başarıyla silindi.", "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information);
                
                // Local state update
                _cachedAllCards = null;
                Markalar.Remove(card);
                _allCards.Remove(card);
            }
            else
            {
                MessageBox.Show(deleteResult.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
