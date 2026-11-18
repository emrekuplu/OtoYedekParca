using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OtoYedekParca.Core.DTOs;
using OtoYedekParca.Service.Interfaces;
using OtoYedekParca.UI.Services;

namespace OtoYedekParca.UI.ViewModels;

public partial class SatisRaporViewModel : ObservableObject, IDisposable
{
    private readonly IProductService _productService;
    private readonly INavigationService _navigationService;
    private readonly IDatabaseNotificationService _notificationService;

    private List<SatisRaporDto> _allItems = new();
    private bool _isDisposed;
    private bool _isBulkDateUpdating;
    private bool _pendingRefresh;

    [ObservableProperty]
    private bool _isTarihAraligiModu;

    [ObservableProperty]
    private DateTime _baslangicTarihi = DateTime.Today;

    [ObservableProperty]
    private DateTime _bitisTarihi = DateTime.Today;

    [ObservableProperty]
    private string _aramaMetni = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ToplamKalemSayisi))]
    [NotifyPropertyChangedFor(nameof(ToplamSatilanUrunAdedi))]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private ObservableCollection<SatisRaporDto> _raporListesi = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private bool _isBusy;

    [ObservableProperty]
    private string _aktifHizliFiltre = "Bugun";

    public int ToplamKalemSayisi => RaporListesi.Count;
    public int ToplamSatilanUrunAdedi => RaporListesi.Sum(x => x.ToplamSatilanAdet);
    public bool IsEmpty => !IsBusy && RaporListesi.Count == 0;

    public SatisRaporViewModel(
        IProductService productService,
        INavigationService navigationService,
        IDatabaseNotificationService notificationService)
    {
        _productService = productService;
        _navigationService = navigationService;
        _notificationService = notificationService;

        _notificationService.OnVeriDegisti += NotificationService_OnVeriDegisti;
    }

    public async Task InitializeAsync()
    {
        await BugunSecAsync();
    }

    private async void NotificationService_OnVeriDegisti(object? sender, string e)
    {
        if (_isDisposed) return;

        try
        {
            if (Application.Current?.Dispatcher != null && !Application.Current.Dispatcher.CheckAccess())
            {
                await Application.Current.Dispatcher.InvokeAsync(async () =>
                {
                    if (!_isDisposed)
                    {
                        await RaporGetirInternalAsync(showErrorDialog: false);
                    }
                });
            }
            else
            {
                await RaporGetirInternalAsync(showErrorDialog: false);
            }
        }
        catch
        {
            // Arka plan senkronizasyon hataları UI akışını bozmasın
        }
    }

    partial void OnAramaMetniChanged(string value)
    {
        ApplyFilter();
    }

    partial void OnBaslangicTarihiChanged(DateTime value)
    {
        if (_isBulkDateUpdating) return;

        if (!IsTarihAraligiModu)
        {
            _isBulkDateUpdating = true;
            try
            {
                BitisTarihi = value;
            }
            finally
            {
                _isBulkDateUpdating = false;
            }

            _ = RaporGetirAsync();
        }
    }

    partial void OnIsTarihAraligiModuChanged(bool value)
    {
        if (_isBulkDateUpdating) return;

        if (!value)
        {
            _isBulkDateUpdating = true;
            try
            {
                BitisTarihi = BaslangicTarihi;
            }
            finally
            {
                _isBulkDateUpdating = false;
            }

            _ = RaporGetirAsync();
        }
    }

    [RelayCommand]
    private async Task BugunSecAsync()
    {
        _isBulkDateUpdating = true;
        try
        {
            AktifHizliFiltre = "Bugun";
            IsTarihAraligiModu = false;
            BaslangicTarihi = DateTime.Today;
            BitisTarihi = DateTime.Today;
        }
        finally
        {
            _isBulkDateUpdating = false;
        }

        await RaporGetirAsync();
    }

    [RelayCommand]
    private async Task DunSecAsync()
    {
        _isBulkDateUpdating = true;
        try
        {
            AktifHizliFiltre = "Dun";
            IsTarihAraligiModu = false;
            var dun = DateTime.Today.AddDays(-1);
            BaslangicTarihi = dun;
            BitisTarihi = dun;
        }
        finally
        {
            _isBulkDateUpdating = false;
        }

        await RaporGetirAsync();
    }

    [RelayCommand]
    private async Task BuAySecAsync()
    {
        _isBulkDateUpdating = true;
        try
        {
            AktifHizliFiltre = "BuAy";
            IsTarihAraligiModu = true;
            var bugun = DateTime.Today;
            BaslangicTarihi = new DateTime(bugun.Year, bugun.Month, 1);
            BitisTarihi = bugun;
        }
        finally
        {
            _isBulkDateUpdating = false;
        }

        await RaporGetirAsync();
    }

    [RelayCommand]
    private async Task RaporGetirAsync()
    {
        UpdateAktifHizliFiltreByDates();
        await RaporGetirInternalAsync(showErrorDialog: true);
    }

    [RelayCommand]
    private void AramaTemizle()
    {
        AramaMetni = string.Empty;
    }

    [RelayCommand]
    private void GeriDon()
    {
        _navigationService.NavigateTo<MarkalarViewModel>();
    }

    private void UpdateAktifHizliFiltreByDates()
    {
        var bugun = DateTime.Today;
        var dun = bugun.AddDays(-1);
        var ayBasi = new DateTime(bugun.Year, bugun.Month, 1);

        if (BaslangicTarihi.Date == bugun && BitisTarihi.Date == bugun)
            AktifHizliFiltre = "Bugun";
        else if (BaslangicTarihi.Date == dun && BitisTarihi.Date == dun)
            AktifHizliFiltre = "Dun";
        else if (BaslangicTarihi.Date == ayBasi && BitisTarihi.Date == bugun)
            AktifHizliFiltre = "BuAy";
        else
            AktifHizliFiltre = "Ozel";
    }

    private async Task RaporGetirInternalAsync(bool showErrorDialog)
    {
        if (_isDisposed) return;
        if (IsBusy)
        {
            _pendingRefresh = true;
            return;
        }

        IsBusy = true;
        try
        {
            var result = await _productService.GetSatisRaporuAsync(BaslangicTarihi, BitisTarihi);
            if (_isDisposed) return;

            if (result.IsSuccess && result.Data != null)
            {
                _allItems = result.Data.ToList();
                ApplyFilter();
            }
            else if (showErrorDialog)
            {
                MessageBox.Show(result.Message, "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        catch (Exception ex)
        {
            if (showErrorDialog)
            {
                MessageBox.Show($"Satış raporu yüklenirken hata oluştu: {ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        finally
        {
            IsBusy = false;
            if (_pendingRefresh && !_isDisposed)
            {
                _pendingRefresh = false;
                await RaporGetirInternalAsync(showErrorDialog: false);
            }
        }
    }

    private void ApplyFilter()
    {
        if (_isDisposed) return;

        IEnumerable<SatisRaporDto> filtered = _allItems;

        if (!string.IsNullOrWhiteSpace(AramaMetni))
        {
            var query = AramaMetni.Trim();
            var cleanCode = query.Replace(" ", "").Replace("-", "").ToLowerInvariant();

            filtered = filtered.Where(item =>
                ContainsTurkish(item.ParcaAdi, query) ||
                ContainsTurkish(item.UreticiFirma, query) ||
                (!string.IsNullOrEmpty(item.Barkod) &&
                 item.Barkod.Replace(" ", "").Replace("-", "").ToLowerInvariant().Contains(cleanCode)));
        }

        var list = filtered.ToList();

        if (Application.Current?.Dispatcher != null && !Application.Current.Dispatcher.CheckAccess())
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                RaporListesi = new ObservableCollection<SatisRaporDto>(list);
            });
        }
        else
        {
            RaporListesi = new ObservableCollection<SatisRaporDto>(list);
        }
    }

    private static bool ContainsTurkish(string? source, string search)
    {
        if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(search))
            return false;

        static string Normalize(string text) =>
            text.Replace("I", "ı")
                .Replace("İ", "i")
                .Replace("Ş", "ş")
                .Replace("Ç", "ç")
                .Replace("Ğ", "ğ")
                .Replace("Ö", "ö")
                .Replace("Ü", "ü")
                .ToLowerInvariant();

        return Normalize(source).Contains(Normalize(search));
    }

    public void Dispose()
    {
        if (_isDisposed) return;
        _isDisposed = true;

        _notificationService.OnVeriDegisti -= NotificationService_OnVeriDegisti;
        GC.SuppressFinalize(this);
    }
}
