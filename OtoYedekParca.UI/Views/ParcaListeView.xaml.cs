using System.Windows;
using System.Windows.Controls;

namespace OtoYedekParca.UI.Views;
public partial class ParcaListeView : UserControl
{
    public ParcaListeView() { InitializeComponent(); }

    private void CopyParcaAdi_Click(object sender, RoutedEventArgs e)
    {
        CopyToClipboard("ParcaAdi");
    }

    private void CopyBarkod_Click(object sender, RoutedEventArgs e)
    {
        CopyToClipboard("Barkod");
    }

    private void CopyOem_Click(object sender, RoutedEventArgs e)
    {
        CopyToClipboard("OemKodu");
    }

    private void CopyToClipboard(string propertyName)
    {
        if (MainDataGrid.SelectedItem != null)
        {
            var propInfo = MainDataGrid.SelectedItem.GetType().GetProperty(propertyName);
            if (propInfo != null)
            {
                var val = propInfo.GetValue(MainDataGrid.SelectedItem) as string;
                if (!string.IsNullOrWhiteSpace(val))
                {
                    try { Clipboard.SetText(val); } catch { }
                }
            }
        }
    }

    protected override void OnPreviewKeyDown(System.Windows.Input.KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);

        // F2: Barkod okutma kutusuna odaklan
        if (e.Key == System.Windows.Input.Key.F2)
        {
            TxtBarkodOkut.Focus();
            TxtBarkodOkut.SelectAll();
            e.Handled = true;
        }
        // ESC: Aramayı temizle ve odaklan
        else if (e.Key == System.Windows.Input.Key.Escape)
        {
            if (DataContext is ViewModels.ParcaListeViewModel vm)
            {
                vm.ListeFiltre = string.Empty;
            }
            TxtArama.Focus();
            e.Handled = true;
        }
        // F3 veya Ctrl+F: Aramaya odaklan ve tüm metni seç
        else if (e.Key == System.Windows.Input.Key.F3 || 
                (e.Key == System.Windows.Input.Key.F && System.Windows.Input.Keyboard.Modifiers.HasFlag(System.Windows.Input.ModifierKeys.Control)))
        {
            TxtArama.Focus();
            TxtArama.SelectAll();
            e.Handled = true;
        }
    }

    private async void TxtBarkodOkut_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter || e.Key == System.Windows.Input.Key.Return)
        {
            e.Handled = true;
            if (DataContext is ViewModels.ParcaListeViewModel vm)
            {
                await vm.BarkodOkutAsync();
            }
            TxtBarkodOkut.Focus();
            TxtBarkodOkut.SelectAll();
        }
    }

    private void ScrollViewer_PreviewMouseWheel(object sender, System.Windows.Input.MouseWheelEventArgs e)
    {
        if (sender is ScrollViewer scv)
        {
            // Scroll to left/right horizontally with mouse wheel
            scv.ScrollToHorizontalOffset(scv.HorizontalOffset - e.Delta);
            e.Handled = true;
        }
    }
}
