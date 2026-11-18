using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OtoYedekParca.Core.Entities;
using OtoYedekParca.Core.DTOs;
using OtoYedekParca.Core.Helpers;
using OtoYedekParca.Service.Interfaces;
using OtoYedekParca.UI.Services;
using OtoYedekParca.UI.Views;
using Microsoft.Extensions.DependencyInjection;

namespace OtoYedekParca.UI.ViewModels;

public partial class ParcaListeViewModel : ObservableObject, INavigationCleanup
{
    private readonly IProductService _productService;
    private readonly INavigationService _navigationService;
    private readonly IServiceProvider _serviceProvider;
    private readonly IBackupService _backupService;
    private readonly IDatabaseNotificationService _notificationService;
    private readonly IServiceScopeFactory _scopeFactory;
    private bool _isDisposed;

    [ObservableProperty]
    private string _baslik = string.Empty;

    [ObservableProperty]
    private ObservableCollection<UrunKartDto> _urunler = new();

    [ObservableProperty]
    private string _listeFiltre = string.Empty;

    [ObservableProperty]
    private bool _isDigerMarkalar;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private ObservableCollection<Kategori> _anaKategoriler = new();

    [ObservableProperty]
    private ObservableCollection<Kategori> _altKategoriler = new();

    [ObservableProperty]
    private UrunKartDto? _selectedUrun;

    [ObservableProperty]
    private bool _bildirimGorunur;

    [ObservableProperty]
    private string _bildirimMetni = string.Empty;

    [ObservableProperty]
    private string _barkodGiris = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSorgulaModu))]
    private bool _isHizliSatisModu = true;

    public bool IsSorgulaModu => !IsHizliSatisModu;

    [ObservableProperty]
    private bool _satisBildirimGorunur;

    [ObservableProperty]
    private string _satisBildirimMetni = string.Empty;

    [ObservableProperty]
    private bool _geriAlGorunur;

    [ObservableProperty]
    private bool _isSatisBildirimUyari;

    private int? _sonSatilanUrunId;
    private bool _isUndoing;
    private System.Threading.CancellationTokenSource? _satisBildirimCts;
    private readonly Queue<string> _barkodKuyrugu = new();
    private bool _isProcessingBarkodQueue;

    [ObservableProperty]
    private Kategori? _seciliAnaKategori;

    [ObservableProperty]
    private Kategori? _seciliAltKategori;

    public bool AltKategoriPanelGorunur => SeciliAnaKategori != null && SeciliAnaKategori.Id > 0 && AltKategoriler.Count > 0;

    private List<Kategori> _tumKategorilerDb = new();

    private int? _currentMarkaId;
    private string? _currentMarkaAdi;
    private string? _currentArama;
    private IEnumerable<UrunKartDto> _allUrunler = new List<UrunKartDto>();
    private DateTime _sonKontrolTarihi = DateTime.UtcNow;

    public ParcaListeViewModel(
        IProductService productService, 
        INavigationService navigationService, 
        IServiceProvider serviceProvider, 
        IBackupService backupService,
        IDatabaseNotificationService notificationService,
        IServiceScopeFactory scopeFactory)
    {
        _productService = productService;
        _navigationService = navigationService;
        _serviceProvider = serviceProvider;
        _backupService = backupService;
        _notificationService = notificationService;
        _scopeFactory = scopeFactory ?? serviceProvider.GetRequiredService<IServiceScopeFactory>();
        
        _notificationService.OnVeriDegisti += NotificationService_OnVeriDegisti;
        
        _ = LoadKategorilerAsync();
    }

    private async Task LoadKategorilerAsync()
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<OtoYedekParca.Data.Context.AppDbContext>();
            var kategoriler = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(context.Kategoriler);
            if (_isDisposed) return;
            _tumKategorilerDb = kategoriler;
            
            if (Application.Current?.Dispatcher != null)
            {
                await Application.Current.Dispatcher.InvokeAsync(() => {
                    if (_isDisposed) return;
                    var list = new ObservableCollection<Kategori>
                    {
                        new Kategori { Id = 0, Ad = "Tümü" }
                    };
                    
                    var anaList = _tumKategorilerDb.Where(k => k.UstKategoriId == null).OrderBy(x => x.Id).ToList();
                    foreach (var k in anaList)
                        list.Add(k);
                    
                    AnaKategoriler = list;
                    SeciliAnaKategori = list.First();
                });
            }
        }
        catch
        {
            
        }
    }

    private async void NotificationService_OnVeriDegisti(object? sender, string e)
    {
        if (_isDisposed) return;

        try
        {
            int? changedId = null;
            if (int.TryParse(e, out int id))
            {
                changedId = id;
            }
            else if (!string.IsNullOrWhiteSpace(e))
            {
                // JSON formatında ise id değerini güvenle ayıkla
                try
                {
                    using var doc = JsonDocument.Parse(e);
                    var root = doc.RootElement;
                    if (root.ValueKind == JsonValueKind.Object)
                    {
                        if (root.TryGetProperty("id", out var idProp) ||
                            root.TryGetProperty("Id", out idProp) ||
                            root.TryGetProperty("urunId", out idProp) ||
                            root.TryGetProperty("UrunId", out idProp))
                        {
                            if (idProp.TryGetInt32(out int parsedId))
                            {
                                changedId = parsedId;
                            }
                        }
                    }
                }
                catch
                {
                    // Geçersiz JSON durumunda yoksay
                }
            }

            using (var scope = _scopeFactory.CreateScope())
            {
                var scopedProductService = scope.ServiceProvider.GetRequiredService<IProductService>();
                await PerformDeltaSyncAsync(scopedProductService, changedId);
            }
        }
        catch
        {
            
        }
    }

    private async Task<HashSet<int>?> PerformDeltaSyncAsync(IProductService? scopedProductService = null, int? changedId = null)
    {
        if (_isDisposed || IsBusy) return null;

        if (scopedProductService != null)
        {
            return await ExecuteDeltaSyncInternalAsync(scopedProductService, changedId);
        }

        using var scope = _scopeFactory.CreateScope();
        var scopedService = scope.ServiceProvider.GetRequiredService<IProductService>();
        return await ExecuteDeltaSyncInternalAsync(scopedService, changedId);
    }

    private async Task<HashSet<int>?> ExecuteDeltaSyncInternalAsync(IProductService scopedProductService, int? changedId = null)
    {
        if (_isDisposed) return null;

        var syncBaslangic = DateTime.UtcNow;
        var guvenliTarih = _sonKontrolTarihi.AddMinutes(-2);
        var result = await scopedProductService.GetUpdatedProductsAsync(guvenliTarih);
        if (_isDisposed) return null;

        var updatedList = (result.IsSuccess && result.Data != null)
            ? result.Data.ToList()
            : new List<UrunKartDto>();
        var updatedIds = updatedList.Select(u => u.Id).ToHashSet();

        if (changedId.HasValue)
        {
            var byIdResult = await scopedProductService.GetProductByIdAsync(changedId.Value);
            if (_isDisposed) return null;

            if (byIdResult.IsSuccess && byIdResult.Data != null)
            {
                var detay = byIdResult.Data;
                var existingItem = _allUrunler.FirstOrDefault(u => u.Id == detay.Id);
                var kategoriAd = detay.KategoriId.HasValue
                    ? _tumKategorilerDb.FirstOrDefault(k => k.Id == detay.KategoriId.Value)?.Ad ?? existingItem?.KategoriAd
                    : null;

                var mappedDto = new UrunKartDto
                {
                    Id = detay.Id,
                    ParcaAdi = detay.ParcaAdi,
                    UreticiFirma = detay.UreticiFirma,
                    RafKodu = detay.RafKodu,
                    Barkod = detay.Barkod,
                    StokMiktari = detay.StokMiktari,
                    SatisFiyati = detay.SatisFiyati,
                    KritikStok = detay.KritikStok,
                    KategoriId = detay.KategoriId,
                    KategoriAd = kategoriAd,
                    UyumluMarkaIdleri = detay.UyumluMarkaIdleri ?? new List<int>(),
                    UyumluMarkaAdlari = existingItem?.UyumluMarkaAdlari ?? new List<string>(),
                    AlternatifKodListesi = detay.AlternatifKodlar?.Select(a => $"{a.KodTipi}: {a.Kod}").ToList() ?? new List<string>(),
                    OEMKodlari = detay.AlternatifKodlar?.Select(a => a.Kod).ToList() ?? new List<string>()
                };

                var existingIdx = updatedList.FindIndex(u => u.Id == detay.Id);
                if (existingIdx >= 0)
                {
                    updatedList[existingIdx] = mappedDto;
                }
                else
                {
                    updatedList.Add(mappedDto);
                    updatedIds.Add(detay.Id);
                }
            }
            else if (_allUrunler.Any(u => u.Id == changedId.Value) && Application.Current?.Dispatcher != null)
            {
                await Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    if (_isDisposed) return;

                    var uiItem = Urunler.FirstOrDefault(u => u.Id == changedId.Value);
                    if (uiItem != null) Urunler.Remove(uiItem);

                    var allUrunlerList = _allUrunler.ToList();
                    var allItem = allUrunlerList.FirstOrDefault(u => u.Id == changedId.Value);
                    if (allItem != null) allUrunlerList.Remove(allItem);
                    _allUrunler = allUrunlerList;
                });
            }
        }

        if (updatedList.Count > 0)
        {
            _sonKontrolTarihi = syncBaslangic;

            void ApplyDeltaOnUi()
            {
                if (_isDisposed) return;

                int? selectedId = SelectedUrun?.Id;
                var allUrunlerList = _allUrunler.ToList();
                bool structureChanged = false;

                foreach (var updated in updatedList)
                {
                    var existingAll = allUrunlerList.FirstOrDefault(u => u.Id == updated.Id);
                    bool matchesBrand = !_currentMarkaId.HasValue || updated.UyumluMarkaIdleri.Contains(_currentMarkaId.Value);

                    if (existingAll != null)
                    {
                        if (matchesBrand || updated.Id == _sonSatilanUrunId)
                        {
                            var indexAll = allUrunlerList.IndexOf(existingAll);
                            allUrunlerList[indexAll] = updated;

                            var existingUi = Urunler.FirstOrDefault(u => u.Id == updated.Id);
                            if (existingUi != null
                                && existingUi.ParcaAdi == updated.ParcaAdi
                                && existingUi.Barkod == updated.Barkod
                                && existingUi.KategoriId == updated.KategoriId)
                            {
                                existingUi.StokMiktari = updated.StokMiktari;
                                existingUi.SatisFiyati = updated.SatisFiyati;
                                allUrunlerList[indexAll] = existingUi;
                            }
                            else
                            {
                                structureChanged = true;
                            }
                        }
                        else
                        {
                            allUrunlerList.Remove(existingAll);
                            structureChanged = true;
                        }
                    }
                    else if (matchesBrand && string.IsNullOrEmpty(_currentArama))
                    {
                        allUrunlerList.Add(updated);
                        structureChanged = true;
                    }
                }

                _allUrunler = allUrunlerList;

                if (structureChanged)
                {
                    _ = ApplyFiltersAsync(selectUrunId: selectedId);
                }
            }

            if (Application.Current?.Dispatcher != null)
            {
                await Application.Current.Dispatcher.InvokeAsync(ApplyDeltaOnUi);
            }
            else
            {
                ApplyDeltaOnUi();
            }
        }

        return updatedIds;
    }



    [RelayCommand]
    private async Task YenileAsync()
    {
        await ReloadDataAsync();
    }

    public async Task InitializeTumParcalar()
    {
        if (_isDisposed) return;

        try
        {
            _currentMarkaId = null;
            _currentMarkaAdi = null;
            _currentArama = null;
            IsDigerMarkalar = false;
            Baslik = "Tüm Parçalar (Genel Stok)";
            
            var result = await Task.Run(async () => 
            {
                using var scope = _scopeFactory.CreateScope();
                var scopedService = scope.ServiceProvider.GetRequiredService<IProductService>();
                return await scopedService.GetAllProductsAsync();
            });

            if (_isDisposed) return;

            if (result.IsSuccess && result.Data != null)
            {
                _allUrunler = result.Data ?? new List<UrunKartDto>();
                await ApplyFiltersAsync();
            }
        }
        catch
        {
            
        }
    }

    public async Task InitializeMarka(int markaId, string markaAdi)
    {
        if (_isDisposed) return;

        try
        {
            _currentMarkaId = markaId;
            _currentMarkaAdi = markaAdi;
            _currentArama = null;
            IsDigerMarkalar = markaAdi.Contains("Diğer", StringComparison.OrdinalIgnoreCase);
            Baslik = $"{markaAdi} Parçaları";
            
            var result = await Task.Run(async () => 
            {
                using var scope = _scopeFactory.CreateScope();
                var scopedService = scope.ServiceProvider.GetRequiredService<IProductService>();
                return await scopedService.GetProductsByBrandAsync(markaId);
            });

            if (_isDisposed) return;

            if (result.IsSuccess && result.Data != null)
            {
                _allUrunler = result.Data ?? new List<UrunKartDto>();
                await ApplyFiltersAsync();
            }
        }
        catch
        {
            
        }
    }

    public async Task InitializeArama(string query)
    {
        if (_isDisposed) return;

        try
        {
            _currentMarkaId = null;
            _currentMarkaAdi = null;
            _currentArama = query;
            IsDigerMarkalar = false;
            Baslik = $"Arama Sonuçları: {query}";
            
            var result = await Task.Run(async () => 
            {
                using var scope = _scopeFactory.CreateScope();
                var scopedService = scope.ServiceProvider.GetRequiredService<IProductService>();
                return await scopedService.SearchProductsAsync(query);
            });

            if (_isDisposed) return;

            if (result.IsSuccess && result.Data != null)
            {
                _allUrunler = result.Data ?? new List<UrunKartDto>();
                await ApplyFiltersAsync();
            }
        }
        catch
        {
            
        }
    }

    partial void OnSeciliAnaKategoriChanged(Kategori? value)
    {
        AltKategoriler.Clear();
        SeciliAltKategori = null;

        if (value != null && value.Id > 0)
        {
            var altList = _tumKategorilerDb.Where(k => k.UstKategoriId == value.Id).OrderBy(k => k.Id).ToList();
            if (altList.Any())
            {
                AltKategoriler.Add(new Kategori { Id = 0, Ad = "Tümü (Alt)" });
                foreach (var a in altList)
                    AltKategoriler.Add(a);
                SeciliAltKategori = AltKategoriler.First();
            }
        }
        OnPropertyChanged(nameof(AltKategoriPanelGorunur));
        _ = ApplyFiltersAsync();
    }

    partial void OnSeciliAltKategoriChanged(Kategori? value)
    {
        _ = ApplyFiltersAsync();
    }

    private System.Threading.CancellationTokenSource? _searchCts;
    private int _filterRequestId;

    partial void OnListeFiltreChanged(string value)
    {
        if (_isDisposed) return;

        _searchCts?.Cancel();
        _searchCts?.Dispose();
        _searchCts = new System.Threading.CancellationTokenSource();
        var token = _searchCts.Token;

        Task.Run(async () =>
        {
            try
            {
                await Task.Delay(300, token);
                if (!token.IsCancellationRequested && !_isDisposed)
                {
                    await ApplyFiltersAsync(cancellationToken: token);
                }
            }
            catch (OperationCanceledException)
            {
                // Ignored
            }
        }, token);
    }

    [RelayCommand]
    private void FiltreyiTemizle()
    {
        ListeFiltre = string.Empty;
        _searchCts?.Cancel();
        if (AnaKategoriler.Any())
        {
            SeciliAnaKategori = AnaKategoriler.First();
        }
        OnPropertyChanged(nameof(AltKategoriPanelGorunur));
        _ = ApplyFiltersAsync();
    }

    private static string BuildSearchText(UrunKartDto u)
    {
        var barkodTemiz = SearchHelper.NormalizeCode(u.Barkod);
        var rafTemiz = SearchHelper.NormalizeCode(u.RafKodu);
        var oemKodlari = string.Join(" ", u.OEMKodlari);
        var oemTemiz = string.Join(" ", u.OEMKodlari.Select(SearchHelper.NormalizeCode));
        var altKodlar = string.Join(" ", u.AlternatifKodListesi);

        return $"{u.ParcaAdi} {u.Barkod} {barkodTemiz} {oemKodlari} {oemTemiz} {altKodlar} {u.UreticiFirma} {u.UyumluMarkalarMetni} {u.RafKodu} {rafTemiz}";
    }

    private static bool IsExactBarcodeOrOemMatch(UrunKartDto u, string cleanQuery)
    {
        if (string.IsNullOrEmpty(cleanQuery))
            return false;

        if (!string.IsNullOrEmpty(u.Barkod) && SearchHelper.NormalizeCode(u.Barkod) == cleanQuery)
            return true;

        return u.OEMKodlari.Any(k => !string.IsNullOrEmpty(k) && SearchHelper.NormalizeCode(k) == cleanQuery);
    }

    private static List<UrunKartDto> ComputeFilteredUrunler(
        List<UrunKartDto> source,
        Kategori? anaKategori,
        Kategori? altKategori,
        List<Kategori> tumKategoriler,
        string? listeFiltre)
    {
        IEnumerable<UrunKartDto> filtered = source;

        if (anaKategori != null && anaKategori.Id > 0)
        {
            if (altKategori != null && altKategori.Id > 0)
            {
                filtered = filtered.Where(u => u.KategoriId == altKategori.Id);
            }
            else
            {
                var anaKategoriVeAltKategoriler = tumKategoriler
                    .Where(k => k.Id == anaKategori.Id || k.UstKategoriId == anaKategori.Id)
                    .Select(k => k.Id)
                    .ToHashSet();

                filtered = filtered.Where(u => u.KategoriId.HasValue && anaKategoriVeAltKategoriler.Contains(u.KategoriId.Value));
            }
        }

        if (!string.IsNullOrWhiteSpace(listeFiltre))
        {
            var tokens = SearchHelper.Tokenize(listeFiltre);
            var cleanQuery = SearchHelper.NormalizeCode(listeFiltre);

            filtered = filtered
                .Where(u => SearchHelper.MatchesAllTokens(BuildSearchText(u), tokens))
                .OrderByDescending(u => IsExactBarcodeOrOemMatch(u, cleanQuery));
        }

        return filtered.ToList();
    }

    private async Task ApplyFiltersAsync(int? selectUrunId = null, CancellationToken cancellationToken = default)
    {
        if (_isDisposed || cancellationToken.IsCancellationRequested) return;

        int requestId = Interlocked.Increment(ref _filterRequestId);
        var sourceSnapshot = _allUrunler as List<UrunKartDto> ?? _allUrunler.ToList();
        var anaKat = SeciliAnaKategori;
        var altKat = SeciliAltKategori;
        var tumKatSnapshot = _tumKategorilerDb.ToList();
        var filtre = ListeFiltre;

        var filteredList = await Task.Run(
            () => ComputeFilteredUrunler(sourceSnapshot, anaKat, altKat, tumKatSnapshot, filtre),
            cancellationToken);

        if (_isDisposed || cancellationToken.IsCancellationRequested || requestId != _filterRequestId)
            return;

        if (Application.Current?.Dispatcher != null)
        {
            await Application.Current.Dispatcher.InvokeAsync(() =>
            {
                if (_isDisposed || requestId != _filterRequestId) return;
                Urunler = new ObservableCollection<UrunKartDto>(filteredList);
                if (selectUrunId.HasValue)
                {
                    SelectedUrun = Urunler.FirstOrDefault(u => u.Id == selectUrunId.Value);
                }
            });
        }
        else
        {
            Urunler = new ObservableCollection<UrunKartDto>(filteredList);
            if (selectUrunId.HasValue)
            {
                SelectedUrun = Urunler.FirstOrDefault(u => u.Id == selectUrunId.Value);
            }
        }
    }

    [RelayCommand]
    private void GeriDon()
    {
        _navigationService.NavigateTo<MarkalarViewModel>();
    }

    [RelayCommand]
    private async Task OpenYeniParcaModal()
    {
        var window = _serviceProvider.GetRequiredService<YeniParcaWindow>();
        if (window != null && window.DataContext is YeniParcaViewModel vm)
        {
            await vm.InitializeAsync(_currentMarkaId);
            var result = window.ShowDialog();
            if (result == true)
            {
                await ReloadDataAsync();
            }
        }
    }

    [RelayCommand]
    public async Task KopyalaAsync(string? metin)
    {
        if (string.IsNullOrWhiteSpace(metin)) return;
        
        try
        {
            Clipboard.SetText(metin);
            BildirimMetni = $"Kopyalandı: {metin}";
            BildirimGorunur = true;
            
            await Task.Delay(1500);
            BildirimGorunur = false;
        }
        catch
        {
            // Clipboard thread erişim hatası olursa yut
        }
    }

    [RelayCommand]
    public async Task StokAzaltAsync(UrunKartDto urun)
    {
        if (urun == null || urun.StokMiktari <= 0) return;

        try
        {
            var result = await _productService.DecreaseStockAsync(urun.Id, 1);
            if (result.Data >= 0)
            {
                urun.StokMiktari = result.Data;
                var allItem = _allUrunler.FirstOrDefault(u => u.Id == urun.Id);
                if (allItem != null) allItem.StokMiktari = result.Data;
            }

            if (!result.IsSuccess)
            {
                MessageBox.Show(result.Message, "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Stok güncellenirken hata oluştu: {ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    public async Task StokArtirAsync(UrunKartDto urun)
    {
        if (urun == null) return;

        try
        {
            var result = await _productService.IncreaseStockAsync(urun.Id, 1);
            if (result.Data >= 0)
            {
                urun.StokMiktari = result.Data;
                var allItem = _allUrunler.FirstOrDefault(u => u.Id == urun.Id);
                if (allItem != null) allItem.StokMiktari = result.Data;
            }

            if (!result.IsSuccess)
            {
                MessageBox.Show(result.Message, "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Stok güncellenirken hata oluştu: {ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private async Task Duzenle(UrunKartDto? urun)
    {
        if (urun == null) return;

        var window = _serviceProvider.GetRequiredService<YeniParcaWindow>();
        if (window != null && window.DataContext is YeniParcaViewModel vm)
        {
            await vm.InitializeForEditAsync(urun.Id);
            var result = window.ShowDialog();
            if (result == true)
            {
                await ReloadDataAsync();
            }
        }
    }

    [RelayCommand]
    private async Task Sil(UrunKartDto? urun)
    {
        if (urun == null) return;

        var confirm = MessageBox.Show(
            $"Bu parçayı ({urun.ParcaAdi}) silmek istediğinize emin misiniz?",
            "Silme Onayı",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm == MessageBoxResult.Yes)
        {
            var result = await _productService.DeleteProductAsync(urun.Id);
            if (result.IsSuccess)
            {
                Urunler.Remove(urun);
                var allList = _allUrunler.ToList();
                allList.Remove(urun);
                _allUrunler = allList;
            }
            else
            {
                MessageBox.Show(result.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    [RelayCommand]
    private async Task YeniMarkaEkle()
    {
        var window = _serviceProvider.GetRequiredService<YeniMarkaWindow>();
        if (window.ShowDialog() == true)
        {
            MarkalarViewModel.InvalidateCache();
            await ReloadDataAsync();
        }
    }

    public async Task ReloadDataAsync()
    {
        if (_currentMarkaId.HasValue && _currentMarkaAdi != null)
        {
            await InitializeMarka(_currentMarkaId.Value, _currentMarkaAdi);
        }
        else if (!string.IsNullOrEmpty(_currentArama))
        {
            await InitializeArama(_currentArama);
        }
        else
        {
            await InitializeTumParcalar();
        }
    }

    [RelayCommand]
    private void SorgulaModuSec() => IsHizliSatisModu = false;

    [RelayCommand]
    private void HizliSatisModuSec() => IsHizliSatisModu = true;

    [RelayCommand]
    private void AramaTemizle() => ListeFiltre = string.Empty;

    [RelayCommand]
    private void BarkodTemizle() => BarkodGiris = string.Empty;

    [RelayCommand(AllowConcurrentExecutions = true)]
    public async Task BarkodOkutAsync()
    {
        var girilen = BarkodGiris?.Trim();
        if (!string.IsNullOrWhiteSpace(girilen))
        {
            BarkodGiris = string.Empty;
            _barkodKuyrugu.Enqueue(girilen);
        }

        if (_isProcessingBarkodQueue) return;

        _isProcessingBarkodQueue = true;
        try
        {
            while (_barkodKuyrugu.TryDequeue(out var barkod) && !_isDisposed)
            {
                await ProcessSingleBarkodAsync(barkod);
            }
        }
        finally
        {
            _isProcessingBarkodQueue = false;
        }
    }

    private async Task ProcessSingleBarkodAsync(string barkod)
    {
        try
        {
            if (!IsHizliSatisModu)
            {
                if (AnaKategoriler.Any())
                {
                    SeciliAnaKategori = AnaKategoriler.First();
                }

                ListeFiltre = barkod;
                _searchCts?.Cancel();
                await ApplyFiltersAsync();

                if (!Urunler.Any())
                {
                    var scanResult = await _productService.ProcessBarcodeScanAsync(barkod, isDirectSale: false);
                    if (scanResult.IsSuccess && scanResult.Data != null && scanResult.Data.EslesenUrunler.Any())
                    {
                        var allList = _allUrunler.ToList();
                        foreach (var found in scanResult.Data.EslesenUrunler)
                        {
                            if (!allList.Any(u => u.Id == found.Id))
                            {
                                allList.Add(found);
                            }
                        }
                        _allUrunler = allList;
                        Urunler = new ObservableCollection<UrunKartDto>(scanResult.Data.EslesenUrunler);
                        SelectedUrun = Urunler.FirstOrDefault();
                        ShowSatisBildirim(scanResult.Message, geriAlAktif: false, isUyari: false, sureMs: 3000);
                    }
                    else
                    {
                        ShowSatisBildirim($"⚠ {scanResult.Message}", geriAlAktif: false, isUyari: true, sureMs: 4000);
                    }
                }
                else
                {
                    SelectedUrun = Urunler.FirstOrDefault();
                }

                return;
            }

            var result = await _productService.ProcessBarcodeScanAsync(barkod, isDirectSale: true);
            if (!result.IsSuccess || result.Data == null)
            {
                if (result.Data?.IslemGorenUrun != null)
                {
                    UpdateLocalStock(result.Data.IslemGorenUrun);
                }
                ShowSatisBildirim($"⚠ {result.Message}", geriAlAktif: false, isUyari: true, sureMs: 5000);
                return;
            }

            if (result.Data.CokluEslesme)
            {
                _allUrunler = result.Data.EslesenUrunler;
                Urunler = new ObservableCollection<UrunKartDto>(result.Data.EslesenUrunler);
                SelectedUrun = Urunler.FirstOrDefault();
                ShowSatisBildirim($"ℹ {result.Message}", geriAlAktif: false, isUyari: true, sureMs: 6000);
                return;
            }

            if (result.Data.TekilUrunSatildi && result.Data.IslemGorenUrun != null)
            {
                var guncel = result.Data.IslemGorenUrun;
                _sonSatilanUrunId = guncel.Id;

                UpdateLocalStock(guncel);
                ShowSatisBildirim(result.Message, geriAlAktif: true, isUyari: false, sureMs: 8000);
            }
        }
        catch (Exception ex)
        {
            ShowSatisBildirim($"⚠ Barkod işlemi sırasında hata oluştu: {ex.Message}", geriAlAktif: false, isUyari: true, sureMs: 5000);
        }
    }

    [RelayCommand]
    public async Task SonSatisiGeriAlAsync()
    {
        if (_isUndoing || !_sonSatilanUrunId.HasValue) return;

        _isUndoing = true;
        var urunId = _sonSatilanUrunId.Value;
        _sonSatilanUrunId = null;
        GeriAlGorunur = false;

        try
        {
            var result = await _productService.UndoLastBarcodeSaleAsync(urunId);

            if (result.IsSuccess && result.Data != null)
            {
                UpdateLocalStock(result.Data);
                ShowSatisBildirim(result.Message, geriAlAktif: false, isUyari: false, sureMs: 4000);
            }
            else
            {
                ShowSatisBildirim($"⚠ {result.Message}", geriAlAktif: false, isUyari: true, sureMs: 5000);
            }
        }
        finally
        {
            _isUndoing = false;
        }
    }

    private void UpdateLocalStock(UrunKartDto guncel)
    {
        var allList = _allUrunler.ToList();
        var existingAll = allList.FirstOrDefault(u => u.Id == guncel.Id);
        if (existingAll != null)
        {
            existingAll.StokMiktari = guncel.StokMiktari;
        }
        else
        {
            allList.Insert(0, guncel);
        }
        _allUrunler = allList;

        var existingUi = Urunler.FirstOrDefault(u => u.Id == guncel.Id);
        if (existingUi != null)
        {
            existingUi.StokMiktari = guncel.StokMiktari;
            SelectedUrun = existingUi;
        }
        else
        {
            Urunler.Insert(0, guncel);
            SelectedUrun = guncel;
        }
    }

    private async void ShowSatisBildirim(string mesaj, bool geriAlAktif, bool isUyari, int sureMs)
    {
        _satisBildirimCts?.Cancel();
        _satisBildirimCts?.Dispose();
        _satisBildirimCts = new System.Threading.CancellationTokenSource();
        var token = _satisBildirimCts.Token;

        SatisBildirimMetni = mesaj;
        GeriAlGorunur = geriAlAktif;
        IsSatisBildirimUyari = isUyari;
        SatisBildirimGorunur = true;

        try
        {
            await Task.Delay(sureMs, token);
            if (!token.IsCancellationRequested && !_isDisposed)
            {
                SatisBildirimGorunur = false;
                GeriAlGorunur = false;
            }
        }
        catch (TaskCanceledException)
        {
            // Yeni bildirim geldiğinde önceki zamanlayıcı iptal edilir
        }
    }

    public void Cleanup()
    {
        if (_isDisposed) return;
        _isDisposed = true;

        _notificationService.OnVeriDegisti -= NotificationService_OnVeriDegisti;
        _searchCts?.Cancel();
        _searchCts?.Dispose();
        _searchCts = null;

        _satisBildirimCts?.Cancel();
        _satisBildirimCts?.Dispose();
        _satisBildirimCts = null;

        _barkodKuyrugu.Clear();
        Urunler.Clear();
        _allUrunler = Array.Empty<UrunKartDto>();
        SelectedUrun = null;
        AnaKategoriler.Clear();
        AltKategoriler.Clear();
        _tumKategorilerDb.Clear();
    }
}
