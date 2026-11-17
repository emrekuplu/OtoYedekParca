using CommunityToolkit.Mvvm.ComponentModel;
namespace OtoYedekParca.UI.Services;
public interface INavigationService
{
    object? CurrentView { get; }
    void NavigateTo<TViewModel>() where TViewModel : ObservableObject;
    void NavigateTo<TViewModel>(Action<TViewModel> initialize) where TViewModel : ObservableObject;
    Task NavigateToAsync<TViewModel>(Func<TViewModel, Task> initializeAsync) where TViewModel : ObservableObject;
}
