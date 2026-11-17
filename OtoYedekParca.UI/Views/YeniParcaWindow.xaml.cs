using System.Windows;
using OtoYedekParca.UI.ViewModels;

namespace OtoYedekParca.UI.Views;

public partial class YeniParcaWindow : Window
{
    public YeniParcaWindow(YeniParcaViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;

        Loaded += (s, e) =>
        {
            MainScrollViewer?.ScrollToTop();
            TxtParcaAdi?.Focus();
        };
    }
}
