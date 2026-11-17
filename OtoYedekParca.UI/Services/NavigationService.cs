using Microsoft.Extensions.DependencyInjection;
using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Windows.Controls;
using OtoYedekParca.UI.ViewModels;
using OtoYedekParca.UI.Views;

namespace OtoYedekParca.UI.Services;

public class NavigationService : ObservableObject, INavigationService
{
    private readonly IServiceProvider _serviceProvider;
    private object? _currentView;

    private readonly Dictionary<Type, Type> _viewModelToViewMap = new()
    {
        { typeof(MarkalarViewModel), typeof(MarkalarView) },
        { typeof(ParcaListeViewModel), typeof(ParcaListeView) },
        { typeof(SatisRaporViewModel), typeof(SatisRaporView) }
    };

    public NavigationService(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public object? CurrentView
    {
        get => _currentView;
        private set
        {
            if (!ReferenceEquals(_currentView, value))
            {
                if (_currentView is System.Windows.FrameworkElement oldElement && oldElement.DataContext is IDisposable disposableVm)
                {
                    disposableVm.Dispose();
                }
                else if (_currentView is IDisposable disposableView)
                {
                    disposableView.Dispose();
                }
            }
            SetProperty(ref _currentView, value);
        }
    }

    private UserControl ResolveView<TViewModel>(TViewModel viewModel) where TViewModel : ObservableObject
    {
        var viewType = _viewModelToViewMap[typeof(TViewModel)];
        var view = (UserControl)_serviceProvider.GetRequiredService(viewType);
        view.DataContext = viewModel;
        return view;
    }

    public void NavigateTo<TViewModel>() where TViewModel : ObservableObject
    {
        var viewModel = _serviceProvider.GetRequiredService<TViewModel>();
        CurrentView = ResolveView(viewModel);
    }

    public void NavigateTo<TViewModel>(Action<TViewModel> initialize) where TViewModel : ObservableObject
    {
        var viewModel = _serviceProvider.GetRequiredService<TViewModel>();
        initialize(viewModel);
        CurrentView = ResolveView(viewModel);
    }

    public async Task NavigateToAsync<TViewModel>(Func<TViewModel, Task> initializeAsync) where TViewModel : ObservableObject
    {
        var viewModel = _serviceProvider.GetRequiredService<TViewModel>();
        // Set CurrentView FIRST, so the UI updates immediately to the new view
        CurrentView = ResolveView(viewModel);
        // Load data in the background AFTER the UI has transitioned
        await initializeAsync(viewModel);
    }
}
