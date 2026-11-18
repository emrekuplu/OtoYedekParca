using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OtoYedekParca.Core.DTOs;
using OtoYedekParca.Core.Enums;
using OtoYedekParca.Core.Entities;
using OtoYedekParca.Service.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace OtoYedekParca.UI.ViewModels;

public partial class MarkaSecimItem : ObservableObject
{
    public int MarkaId { get; set; }
    public required string MarkaAdi { get; set; }
    public string Ad => MarkaAdi;

    [ObservableProperty]
    private bool _isSelected;

    public System.Action? SelectionChanged;

    partial void OnIsSelectedChanged(bool value)
    {
        SelectionChanged?.Invoke();
    }
}

public partial class AlternatifKodItem : ObservableObject
{
    [ObservableProperty]
    private string _kod = string.Empty;
}

public partial class YeniParcaViewModel : ObservableObject
{
    private readonly IProductService _productService;
    private readonly IBrandService _brandService;
    private readonly System.IServiceProvider _serviceProvider;
    private int? _duzenlenenUrunId;

    public bool IsEditMode => _duzenlenenUrunId.HasValue;

    [ObservableProperty]
    private string _pencereBasligi = "Yeni Parça Ekle";

    [ObservableProperty]
    private string _parcaAdi = string.Empty;

    [ObservableProperty]
    private string _ureticiFirma = string.Empty;

    [ObservableProperty]
    private string _rafKodu = string.Empty;

    [ObservableProperty]
    private string _barkod = string.Empty;

    [ObservableProperty]
    private int _stokMiktari;

    [ObservableProperty]
    private int _minimumStok = 3;

    [ObservableProperty]
    private decimal _alisFiyati;

    [ObservableProperty]
    private decimal _satisFiyati;

    [ObservableProperty]
    private ObservableCollection<MarkaSecimItem> _markalar = new();

    [ObservableProperty]
    private ObservableCollection<AlternatifKodItem> _alternatifKodlar = new();

    [ObservableProperty]
    private ObservableCollection<Kategori> _anaKategoriler = new();

    [ObservableProperty]
    private ObservableCollection<Kategori> _altKategoriler = new();

    [ObservableProperty]
    private Kategori? _seciliAnaKategori;

    [ObservableProperty]
    private Kategori? _seciliAltKategori;

    private List<Kategori> _tumKategorilerDb = new();

    [ObservableProperty]
    private string _yeniKod = string.Empty;

    [ObservableProperty]
    private string _markaSearchText = string.Empty;

    [ObservableProperty]
    private bool _isSaving;

    public int SelectedBrandCount => Markalar.Count(m => m.IsSelected);

    public IEnumerable<MarkaSecimItem> SeciliMarkalar => Markalar.Where(m => m.IsSelected);

    public IEnumerable<MarkaSecimItem> FilteredBrands =>
        string.IsNullOrWhiteSpace(MarkaSearchText) 
            ? Markalar 
            : Markalar.Where(m => m.MarkaAdi.StartsWith(MarkaSearchText.Trim(), System.StringComparison.CurrentCultureIgnoreCase))
                      .OrderBy(m => m.MarkaAdi);

    partial void OnMarkaSearchTextChanged(string value)
    {
        OnPropertyChanged(nameof(FilteredBrands));
    }

    public YeniParcaViewModel(IProductService productService, IBrandService brandService, System.IServiceProvider serviceProvider)
    {
        _productService = productService;
        _brandService = brandService;
        _serviceProvider = serviceProvider;
    }

    public async Task InitializeAsync(int? seciliMarkaId)
    {
        _duzenlenenUrunId = null;
        OnPropertyChanged(nameof(IsEditMode));
        PencereBasligi = "Yeni Parça Ekle";
        ParcaAdi = string.Empty;
        UreticiFirma = string.Empty;
        RafKodu = string.Empty;
        Barkod = string.Empty;
        StokMiktari = 0;
        MinimumStok = 3;
        AlisFiyati = 0;
        SatisFiyati = 0;
        AlternatifKodlar.Clear();
        Markalar.Clear();
        AnaKategoriler.Clear();
        AltKategoriler.Clear();
        SeciliAnaKategori = null;
        SeciliAltKategori = null;

        using (var scope = _serviceProvider.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<OtoYedekParca.Data.Context.AppDbContext>();
            _tumKategorilerDb = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(
                Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.AsNoTracking(context.Kategoriler));
        }
        
        foreach (var k in System.Linq.Enumerable.OrderBy(_tumKategorilerDb.Where(x => x.UstKategoriId == null), x => x.Id))
        {
            AnaKategoriler.Add(k);
        }

        var result = await _brandService.GetAllBrandsWithCountAsync();
        if (result.IsSuccess && result.Data != null)
        {
            foreach (var marka in result.Data)
            {
                var item = new MarkaSecimItem
                {
                    MarkaId = marka.MarkaId,
                    MarkaAdi = marka.MarkaAdi,
                    IsSelected = seciliMarkaId == marka.MarkaId
                };
                item.SelectionChanged = () => 
                {
                    OnPropertyChanged(nameof(SelectedBrandCount));
                    OnPropertyChanged(nameof(SeciliMarkalar));
                };
                Markalar.Add(item);
            }
            OnPropertyChanged(nameof(SelectedBrandCount));
            OnPropertyChanged(nameof(SeciliMarkalar));
            OnPropertyChanged(nameof(FilteredBrands));
        }
    }

    public async Task InitializeForEditAsync(int urunId)
    {
        _duzenlenenUrunId = urunId;
        OnPropertyChanged(nameof(IsEditMode));
        Markalar.Clear();
        AlternatifKodlar.Clear();
        AnaKategoriler.Clear();
        AltKategoriler.Clear();
        SeciliAnaKategori = null;
        SeciliAltKategori = null;

        using (var scope = _serviceProvider.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<OtoYedekParca.Data.Context.AppDbContext>();
            _tumKategorilerDb = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(
                Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.AsNoTracking(context.Kategoriler));
        }
        
        foreach (var k in System.Linq.Enumerable.OrderBy(_tumKategorilerDb.Where(x => x.UstKategoriId == null), x => x.Id))
        {
            AnaKategoriler.Add(k);
        }

        var urunResult = await _productService.GetProductByIdAsync(urunId);
        if (!urunResult.IsSuccess || urunResult.Data == null)
            return;

        var urun = urunResult.Data;
        PencereBasligi = $"Parça Düzenle: {urun.ParcaAdi}";
        ParcaAdi = urun.ParcaAdi;
        UreticiFirma = urun.UreticiFirma;
        RafKodu = urun.RafKodu ?? string.Empty;
        Barkod = urun.Barkod ?? string.Empty;
        StokMiktari = urun.StokMiktari;
        MinimumStok = urun.KritikStok;
        AlisFiyati = urun.AlisFiyati;
        SatisFiyati = urun.SatisFiyati;
        if (urun.KategoriId.HasValue)
        {
            var dbCat = _tumKategorilerDb.FirstOrDefault(k => k.Id == urun.KategoriId.Value);
            if (dbCat != null)
            {
                if (dbCat.UstKategoriId == null)
                {
                    SeciliAnaKategori = AnaKategoriler.FirstOrDefault(k => k.Id == dbCat.Id);
                }
                else
                {
                    SeciliAnaKategori = AnaKategoriler.FirstOrDefault(k => k.Id == dbCat.UstKategoriId);
                    // OnSeciliAnaKategoriChanged tetiklenecek ve AltKategoriler dolacak
                    SeciliAltKategori = AltKategoriler.FirstOrDefault(k => k.Id == dbCat.Id);
                }
            }
        }

        foreach (var kod in urun.AlternatifKodlar)
        {
            AlternatifKodlar.Add(new AlternatifKodItem { Kod = kod.Kod });
        }

        var brandResult = await _brandService.GetAllBrandsWithCountAsync();
        if (brandResult.IsSuccess && brandResult.Data != null)
        {
            foreach (var marka in brandResult.Data)
            {
                var item = new MarkaSecimItem
                {
                    MarkaId = marka.MarkaId,
                    MarkaAdi = marka.MarkaAdi,
                    IsSelected = urun.UyumluMarkaIdleri.Contains(marka.MarkaId)
                };
                item.SelectionChanged = () => 
                {
                    OnPropertyChanged(nameof(SelectedBrandCount));
                    OnPropertyChanged(nameof(SeciliMarkalar));
                };
                Markalar.Add(item);
            }
            OnPropertyChanged(nameof(SelectedBrandCount));
            OnPropertyChanged(nameof(SeciliMarkalar));
            OnPropertyChanged(nameof(FilteredBrands));
        }
    }

    [RelayCommand]
    private void MarkaSeciminiKaldir(MarkaSecimItem? item)
    {
        if (item != null)
        {
            item.IsSelected = false;
        }
    }

    [RelayCommand]
    private void MarkaAramaTemizle()
    {
        MarkaSearchText = string.Empty;
    }

    [RelayCommand]
    private void TumunuTemizle()
    {
        foreach (var m in Markalar)
        {
            m.IsSelected = false;
        }
        OnPropertyChanged(nameof(SelectedBrandCount));
        OnPropertyChanged(nameof(SeciliMarkalar));
        OnPropertyChanged(nameof(FilteredBrands));
    }

    [RelayCommand]
    private void KodEkle()
    {
        if (!string.IsNullOrWhiteSpace(YeniKod))
        {
            AlternatifKodlar.Add(new AlternatifKodItem { Kod = YeniKod });
            YeniKod = string.Empty;
        }
    }

    [RelayCommand]
    private void KodSil(AlternatifKodItem item)
    {
        if (item != null)
        {
            AlternatifKodlar.Remove(item);
        }
    }

    [RelayCommand]
    private async Task Kaydet(Window window)
    {
        if (IsSaving) return;
        
        if (string.IsNullOrWhiteSpace(ParcaAdi))
        {
            MessageBox.Show("Parça Adı zorunludur.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(UreticiFirma))
        {
            MessageBox.Show("Üretici Firma zorunludur.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var dto = new UrunKayitDto
        {
            ParcaAdi = ParcaAdi,
            UreticiFirma = UreticiFirma,
            RafKodu = string.IsNullOrWhiteSpace(RafKodu) ? null : RafKodu,
            Barkod = string.IsNullOrWhiteSpace(Barkod) ? null : Barkod,
            StokMiktari = StokMiktari,
            AlisFiyati = AlisFiyati,
            SatisFiyati = SatisFiyati,
            KritikStok = MinimumStok,
            KategoriId = SeciliAltKategori?.Id ?? SeciliAnaKategori?.Id,
            SecilenMarkaIdleri = Markalar.Where(m => m.IsSelected).Select(m => m.MarkaId).ToList(),
            AlternatifKodlar = AlternatifKodlar.Select(k => new ParcaBarkodKodDto { Kod = k.Kod, KodTipi = KodTipi.OEM }).ToList()
        };

        IsSaving = true;
        try
        {
            var result = _duzenlenenUrunId.HasValue
                ? await _productService.UpdateProductAsync(_duzenlenenUrunId.Value, dto)
                : await _productService.CreateProductAsync(dto);

            if (result.IsSuccess)
            {
                if (window != null)
                {
                    window.DialogResult = true;
                    window.Close();
                }
            }
            else
            {
                MessageBox.Show(result.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        finally
        {
            IsSaving = false;
        }
    }

    [RelayCommand]
    private void Vazgec(Window window)
    {
        if (window != null)
        {
            window.DialogResult = false;
            window.Close();
        }
    }

    [RelayCommand]
    private async Task ParcaSil(Window window)
    {
        if (!_duzenlenenUrunId.HasValue || IsSaving) return;

        var confirm = MessageBox.Show($"'{ParcaAdi}' adlı parçayı silmek istediğinize emin misiniz?", "Parça Silme Onayı", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm == MessageBoxResult.Yes)
        {
            IsSaving = true;
            try
            {
                var result = await _productService.DeleteProductAsync(_duzenlenenUrunId.Value);
                if (result.IsSuccess)
                {
                    if (window != null)
                    {
                        window.DialogResult = true;
                        window.Close();
                    }
                }
                else
                {
                    MessageBox.Show(result.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            finally
            {
                IsSaving = false;
            }
        }
    }

    partial void OnSeciliAnaKategoriChanged(Kategori? value)
    {
        AltKategoriler.Clear();
        SeciliAltKategori = null;
        
        if (value != null && value.Id > 0)
        {
            var altList = _tumKategorilerDb.Where(k => k.UstKategoriId == value.Id).OrderBy(k => k.Id).ToList();
            foreach (var a in altList)
            {
                AltKategoriler.Add(a);
            }
        }
    }
}
