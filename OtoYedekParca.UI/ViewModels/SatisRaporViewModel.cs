using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using OtoYedekParca.Core.DTOs;
using OtoYedekParca.Core.Enums;
using OtoYedekParca.Core.Helpers;
using OtoYedekParca.Service.Interfaces;
using OtoYedekParca.UI.Services;
using OtoYedekParca.UI.Views;

namespace OtoYedekParca.UI.ViewModels;

public partial class SatisRaporViewModel : ObservableObject, INavigationCleanup
{
    public const string IslemTuruSatis = "Satışlar (Çıkış)";
    public const string IslemTuruGiris = "Mal Girişleri (Ekleme)";

    private readonly IProductService _productService;
    private readonly INavigationService _navigationService;
    private readonly IDatabaseNotificationService _notificationService;
    private readonly IServiceProvider _serviceProvider;

    private List<SatisRaporDto> _allItems = new();
    private bool _isDisposed;
    private bool _isBulkDateUpdating;
    private bool _pendingRefresh;

    public ObservableCollection<string> IslemTuruListesi { get; } = new()
    {
        IslemTuruSatis,
        IslemTuruGiris
    };

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsGirisModu))]
    [NotifyPropertyChangedFor(nameof(OzetMetni))]
    [NotifyPropertyChangedFor(nameof(BosListeMesaji))]
    private string _seciliIslemTuru = IslemTuruSatis;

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
    [NotifyPropertyChangedFor(nameof(OzetMetni))]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private ObservableCollection<SatisRaporDto> _raporListesi = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private bool _isBusy;

    [ObservableProperty]
    private string _aktifHizliFiltre = "Bugun";

    public bool IsGirisModu => SeciliIslemTuru == IslemTuruGiris;
    public int ToplamKalemSayisi => RaporListesi.Count;
    public int ToplamSatilanUrunAdedi => RaporListesi.Sum(x => x.ToplamSatilanAdet);
    public string OzetMetni => IsGirisModu
        ? $"Toplam {ToplamKalemSayisi} farklı kalem üründen {ToplamSatilanUrunAdedi} adet giriş yapıldı."
        : $"Toplam {ToplamKalemSayisi} farklı kalem üründen {ToplamSatilanUrunAdedi} adet çıkış yapıldı.";
    public string BosListeMesaji => IsGirisModu
        ? "Seçili tarihte henüz giriş kaydı bulunmuyor."
        : "Seçili tarihte henüz satış kaydı bulunmuyor.";
    public bool IsEmpty => !IsBusy && RaporListesi.Count == 0;

    public SatisRaporViewModel(
        IProductService productService,
        INavigationService navigationService,
        IDatabaseNotificationService notificationService,
        IServiceProvider serviceProvider)
    {
        _productService = productService;
        _navigationService = navigationService;
        _notificationService = notificationService;
        _serviceProvider = serviceProvider;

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

    partial void OnSeciliIslemTuruChanged(string value)
    {
        if (_isDisposed) return;
        _ = RaporGetirAsync();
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

    [RelayCommand]
    private async Task UrunDuzenleAsync(SatisRaporDto? item)
    {
        if (item == null || IsBusy) return;

        var urunCheck = await _productService.GetProductByIdAsync(item.UrunId);
        if (!urunCheck.IsSuccess || urunCheck.Data == null)
        {
            MessageBox.Show(urunCheck.Message, "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var window = _serviceProvider.GetRequiredService<YeniParcaWindow>();
        if (window != null && window.DataContext is YeniParcaViewModel vm)
        {
            await vm.InitializeForEditAsync(item.UrunId);
            if (window.ShowDialog() == true)
            {
                await RaporGetirAsync();
            }
        }
    }

    [RelayCommand]
    private async Task IslemIptalEtAsync(SatisRaporDto? item)
    {
        if (item == null || IsBusy) return;

        var islemAdi = IsGirisModu ? "Giriş" : "Satış";
        var confirm = MessageBox.Show(
            $"{item.ParcaAdi} için 1 adet {islemAdi} işlemini iptal edip stoğu güncellemek istiyor musunuz?",
            "İşlem İptal Onayı",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm != MessageBoxResult.Yes) return;

        var hareketTipi = IsGirisModu ? HareketTipi.Giris : HareketTipi.Satis;
        var result = await _productService.CancelStockMovementAsync(item.UrunId, BaslangicTarihi, BitisTarihi, hareketTipi);

        if (result.IsSuccess)
        {
            await RaporGetirAsync();
        }
        else
        {
            MessageBox.Show(result.Message, "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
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
            var hareketTipi = IsGirisModu ? HareketTipi.Giris : HareketTipi.Satis;
            var result = await _productService.GetSatisRaporuAsync(BaslangicTarihi, BitisTarihi, hareketTipi);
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
            var tokens = SearchHelper.Tokenize(AramaMetni);
            var cleanQuery = SearchHelper.NormalizeCode(AramaMetni);

            filtered = filtered
                .Where(item => SearchHelper.MatchesAllTokens(
                    $"{item.ParcaAdi} {item.UreticiFirma} {item.Barkod} {SearchHelper.NormalizeCode(item.Barkod)}",
                    tokens))
                .OrderByDescending(item => !string.IsNullOrEmpty(cleanQuery)
                                        && !string.IsNullOrEmpty(item.Barkod)
                                        && SearchHelper.NormalizeCode(item.Barkod) == cleanQuery);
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

    public void Cleanup()
    {
        if (_isDisposed) return;
        _isDisposed = true;

        _notificationService.OnVeriDegisti -= NotificationService_OnVeriDegisti;
        RaporListesi.Clear();
        _allItems.Clear();
    }
}
