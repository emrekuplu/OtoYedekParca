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
        this.Loaded += async (s, e) => 
        {
            if (DataContext is MainViewModel vm)
                await vm.InitializeAsync();
        };
    }
}
