using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OtoYedekParca.UI.Services;

namespace OtoYedekParca.UI.ViewModels;

public partial class MainViewModel : ObservableObject
{
    public INavigationService Navigation { get; }

    [ObservableProperty]
    private string _aramaMetni = string.Empty;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string _loadingMessage = "Katalog yükleniyor...";

    [ObservableProperty]
    private decimal _toplamMaliyet;

    [ObservableProperty]
    private bool _isMaliyetGizli = true;

    public MainViewModel(INavigationService navigationService)
    {
        Navigation = navigationService;
    }

    public async Task InitializeAsync()
    {
        try
        {
            IsLoading = true;
            Navigation.NavigateTo<MarkalarViewModel>();
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void GlobalSearch()
    {
        if (!string.IsNullOrWhiteSpace(AramaMetni))
        {
            var query = AramaMetni.Trim();
            Navigation.NavigateTo<ParcaListeViewModel>(vm => { _ = vm.InitializeArama(query); });
            AramaMetni = string.Empty;
        }
    }

    [RelayCommand]
    private void HizliAra() => GlobalSearch();

    [RelayCommand]
    private void ToggleMaliyet()
    {
        IsMaliyetGizli = !IsMaliyetGizli;
    }

    [RelayCommand]
    private void MarkalaraGit()
    {
        Navigation.NavigateTo<MarkalarViewModel>();
    }

    [RelayCommand]
    private async Task SatisRaporunaGitAsync()
    {
        await Navigation.NavigateToAsync<SatisRaporViewModel>(async vm => await vm.InitializeAsync());
    }
}
