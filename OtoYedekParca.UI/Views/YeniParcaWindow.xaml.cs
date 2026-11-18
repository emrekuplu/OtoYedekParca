using System.Windows;
using System.Windows.Input;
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
            if (DataContext is YeniParcaViewModel vm && vm.IsEditMode)
            {
                TxtParcaAdi?.Focus();
            }
            else
            {
                TxtBarkod?.Focus();
            }
        };
    }

    private void TxtBarkod_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter || e.Key == Key.Return)
        {
            e.Handled = true;
            TxtParcaAdi?.Focus();
            TxtParcaAdi?.SelectAll();
        }
    }

    private void TxtYeniKod_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter || e.Key == Key.Return)
        {
            e.Handled = true;
            if (DataContext is YeniParcaViewModel vm && vm.KodEkleCommand.CanExecute(null))
            {
                vm.KodEkleCommand.Execute(null);
            }
            TxtYeniKod?.Focus();
        }
    }
}
