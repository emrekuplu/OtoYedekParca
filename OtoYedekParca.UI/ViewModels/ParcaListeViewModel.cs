using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OtoYedekParca.Core.Entities;
using OtoYedekParca.Core.DTOs;
using OtoYedekParca.Service.Interfaces;
using OtoYedekParca.UI.Services;
using OtoYedekParca.UI.Views;
using Microsoft.Extensions.DependencyInjection;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using System;
using System.Text.Json;

namespace OtoYedekParca.UI.ViewModels;

public partial class ParcaListeViewModel : ObservableObject, IDisposable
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
            _tumKategorilerDb = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(context.Kategoriler);
            
            if (Application.Current?.Dispatcher != null)
            {
                await Application.Current.Dispatcher.InvokeAsync(() => {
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

                if (changedId.HasValue)
                {
                    // Silinme kontrolü bağımsız scopedProductService üzerinden (ana DbContext ile çakışmaz)
                    var productCheck = await scopedProductService.GetProductByIdAsync(changedId.Value);
                    if (!productCheck.IsSuccess)
                    {
                        // Ürün DB'de yok, demek ki silinmiş.
                        if (Application.Current?.Dispatcher != null)
                        {
                            await Application.Current.Dispatcher.InvokeAsync(() =>
                            {
                                var uiItem = Urunler.FirstOrDefault(u => u.Id == changedId.Value);
                                if (uiItem != null) Urunler.Remove(uiItem);

                                var allUrunlerList = _allUrunler.ToList();
                                var allItem = allUrunlerList.FirstOrDefault(u => u.Id == changedId.Value);
                                if (allItem != null) allUrunlerList.Remove(allItem);
                                _allUrunler = allUrunlerList;
                            });
                        }
                    }
                }

                await PerformDeltaSyncAsync(scopedProductService);
            }
        }
        catch
        {
            
        }
    }

    private async Task PerformDeltaSyncAsync(IProductService? scopedProductService = null)
    {
        if (_isDisposed || IsBusy) return;

        if (scopedProductService != null)
        {
            await ExecuteDeltaSyncInternalAsync(scopedProductService);
        }
        else
        {
            using var scope = _scopeFactory.CreateScope();
            var scopedService = scope.ServiceProvider.GetRequiredService<IProductService>();
            await ExecuteDeltaSyncInternalAsync(scopedService);
        }
    }

    private async Task ExecuteDeltaSyncInternalAsync(IProductService scopedProductService)
    {
        if (_isDisposed) return;

        var result = await scopedProductService.GetUpdatedProductsAsync(_sonKontrolTarihi);
        if (_isDisposed) return;

        if (result.IsSuccess && result.Data != null && result.Data.Any())
        {
            _sonKontrolTarihi = DateTime.UtcNow;

            if (Application.Current?.Dispatcher != null)
            {
                await Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    if (_isDisposed) return;

                    var selectedId = SelectedUrun?.Id;
                    var allUrunlerList = _allUrunler.ToList();

                    foreach (var updated in result.Data)
                    {
                        var existingAll = allUrunlerList.FirstOrDefault(u => u.Id == updated.Id);
                        bool matchesBrand = !_currentMarkaId.HasValue || updated.UyumluMarkaIdleri.Contains(_currentMarkaId.Value);

                        if (existingAll != null)
                        {
                            if (matchesBrand)
                            {
                                var indexAll = allUrunlerList.IndexOf(existingAll);
                                allUrunlerList[indexAll] = updated;
                            }
                            else
                            {
                                allUrunlerList.Remove(existingAll);
                            }
                        }
                        else if (matchesBrand && string.IsNullOrEmpty(_currentArama))
                        {
                            allUrunlerList.Add(updated);
                        }
                    }

                    _allUrunler = allUrunlerList;
                    ApplyFilters();

                    if (selectedId.HasValue)
                    {
                        SelectedUrun = Urunler.FirstOrDefault(u => u.Id == selectedId.Value);
                    }
                });
            }
        }
    }



    [RelayCommand]
    private async Task YenileAsync()
    {
        await ReloadDataAsync();
    }

    public async Task InitializeTumParcalar()
    {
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

            if (result.IsSuccess && result.Data != null)
            {
                _allUrunler = result.Data ?? new List<UrunKartDto>();
                if (Application.Current?.Dispatcher != null)
                {
                    await Application.Current.Dispatcher.InvokeAsync(() => {
                        ApplyFilters();
                    });
                }
                else
                {
                    ApplyFilters();
                }
            }
        }
        catch
        {
            
        }
    }

    public async Task InitializeMarka(int markaId, string markaAdi)
    {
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

            if (result.IsSuccess && result.Data != null)
            {
                _allUrunler = result.Data ?? new List<UrunKartDto>();
                if (Application.Current?.Dispatcher != null)
                {
                    await Application.Current.Dispatcher.InvokeAsync(() => {
                        ApplyFilters();
                    });
                }
                else
                {
                    ApplyFilters();
                }
            }
        }
        catch
        {
            
        }
    }

    public async Task InitializeArama(string query)
    {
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

            if (result.IsSuccess && result.Data != null)
            {
                _allUrunler = result.Data ?? new List<UrunKartDto>();
                if (Application.Current?.Dispatcher != null)
                {
                    await Application.Current.Dispatcher.InvokeAsync(() => {
                        ApplyFilters();
                    });
                }
                else
                {
                    ApplyFilters();
                }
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
        ApplyFilters();
    }

    partial void OnSeciliAltKategoriChanged(Kategori? value)
    {
        ApplyFilters();
    }

    private System.Threading.CancellationTokenSource? _searchCts;

    partial void OnListeFiltreChanged(string value)
    {
        _searchCts?.Cancel();
        _searchCts = new System.Threading.CancellationTokenSource();
        var token = _searchCts.Token;

        Task.Run(async () =>
        {
            try
            {
                await Task.Delay(300, token);
                if (!token.IsCancellationRequested)
                {
                    if (Application.Current?.Dispatcher != null)
                    {
                        await Application.Current.Dispatcher.InvokeAsync(() => ApplyFilters());
                    }
                    else
                    {
                        ApplyFilters();
                    }
                }
            }
            catch (TaskCanceledException)
            {
                // Ignored
            }
        }, token);
    }

    [RelayCommand]
    private void FiltreyiTemizle()
    {
        ListeFiltre = string.Empty;
        if (AnaKategoriler.Any())
        {
            SeciliAnaKategori = AnaKategoriler.First();
        }
        OnPropertyChanged(nameof(AltKategoriPanelGorunur));
        ApplyFilters();
    }

    private bool ContainsTurkish(string? source, string search)
    {
        if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(search)) return false;
        
        string Normalize(string text)
        {
            return text.Replace("I", "ı").Replace("İ", "i")
                       .Replace("Ş", "ş").Replace("Ç", "ç")
                       .Replace("Ğ", "ğ").Replace("Ö", "ö")
                       .Replace("Ü", "ü").ToLowerInvariant();
        }

        return Normalize(source).Contains(Normalize(search));
    }

    private bool MatchCode(string? source, string cleanSearch)
    {
        if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(cleanSearch)) return false;
        
        string Normalize(string text)
        {
            return text.Replace(" ", "").Replace("-", "").ToLowerInvariant();
        }

        return Normalize(source).Contains(cleanSearch);
    }

    private bool _isFiltering = false;

    private void ApplyFilters()
    {
        if (_isFiltering) return;
        
        try
        {
            _isFiltering = true;
            
            var filtered = _allUrunler.AsEnumerable();

            if (SeciliAnaKategori != null && SeciliAnaKategori.Id > 0)
            {
                if (SeciliAltKategori != null && SeciliAltKategori.Id > 0)
                {
                    filtered = filtered.Where(u => u.KategoriId == SeciliAltKategori.Id);
                }
                else
                {
                    // Sadece seçili ana kategoriye ve o ana kategoriye bağlı alt kategorilere ait ürünler
                    var anaKategoriVeAltKategoriler = _tumKategorilerDb
                        .Where(k => k.Id == SeciliAnaKategori.Id || k.UstKategoriId == SeciliAnaKategori.Id)
                        .Select(k => k.Id).ToList();

                    filtered = filtered.Where(u => u.KategoriId.HasValue && anaKategoriVeAltKategoriler.Contains(u.KategoriId.Value));
                }
            }

            if (!string.IsNullOrWhiteSpace(ListeFiltre))
            {
                var query = ListeFiltre;
                var cleanSearch = query.Replace(" ", "").Replace("-", "").Trim().ToLowerInvariant();
                
                filtered = filtered.Where(u => 
                    ContainsTurkish(u.ParcaAdi, query) || 
                    (u.RafKodu != null && MatchCode(u.RafKodu, cleanSearch)) ||
                    ContainsTurkish(u.UreticiFirma, query) ||
                    (u.Barkod != null && MatchCode(u.Barkod, cleanSearch)) ||
                    u.AlternatifKodListesi.Any(a => MatchCode(a, cleanSearch)));
            }

            if (Application.Current?.Dispatcher != null)
            {
                Application.Current.Dispatcher.Invoke(() => 
                {
                    Urunler = new ObservableCollection<UrunKartDto>(filtered.ToList());
                });
            }
            else
            {
                Urunler = new ObservableCollection<UrunKartDto>(filtered.ToList());
            }
        }
        finally
        {
            _isFiltering = false;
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

    [RelayCommand]
    public async Task BarkodOkutAsync()
    {
        var barkod = BarkodGiris?.Trim();
        if (string.IsNullOrWhiteSpace(barkod)) return;

        BarkodGiris = string.Empty;

        if (!IsHizliSatisModu)
        {
            if (AnaKategoriler.Any())
            {
                SeciliAnaKategori = AnaKategoriler.First();
            }

            ListeFiltre = barkod;
            ApplyFilters();

            if (!Urunler.Any())
            {
                var scanResult = await _productService.ProcessBarcodeScanAsync(barkod, isDirectSale: false);
                if (scanResult.IsSuccess && scanResult.Data != null && scanResult.Data.EslesenUrunler.Any())
                {
                    _allUrunler = scanResult.Data.EslesenUrunler;
                    Urunler = new ObservableCollection<UrunKartDto>(scanResult.Data.EslesenUrunler);
                    SelectedUrun = Urunler.FirstOrDefault();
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

    public void Dispose()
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

        GC.SuppressFinalize(this);
    }
}
