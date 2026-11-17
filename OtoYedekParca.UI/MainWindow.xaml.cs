using System;
using System.Windows;
using OtoYedekParca.UI.ViewModels;

namespace OtoYedekParca.UI;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        this.Activated += MainWindow_Activated;
        this.Loaded += async (s, e) => 
        {
            if (DataContext is MainViewModel vm)
                await vm.InitializeAsync();
        };
    }

    private void MainWindow_Activated(object? sender, EventArgs e)
    {
        if (DataContext is MainViewModel mainViewModel)
        {
            var currentView = mainViewModel.Navigation.CurrentView;
            if (currentView is ParcaListeViewModel parcaVm)
            {
                if (parcaVm.YenileCommand.CanExecute(null))
                    parcaVm.YenileCommand.Execute(null);
            }
            else if (currentView is MarkalarViewModel markalarVm)
            {
                if (markalarVm.YenileCommand.CanExecute(null))
                    markalarVm.YenileCommand.Execute(null);
            }
        }
    }
}
