using System.Windows.Controls;
using System.Windows.Input;

namespace OtoYedekParca.UI.Views;

public partial class SatisRaporView : UserControl
{
    public SatisRaporView()
    {
        InitializeComponent();
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);

        if (e.Key == Key.Escape)
        {
            if (DataContext is ViewModels.SatisRaporViewModel vm)
            {
                vm.AramaMetni = string.Empty;
            }
            TxtArama.Focus();
            e.Handled = true;
        }
        else if (e.Key == Key.F3 ||
                (e.Key == Key.F && Keyboard.Modifiers.HasFlag(ModifierKeys.Control)))
        {
            TxtArama.Focus();
            TxtArama.SelectAll();
            e.Handled = true;
        }
    }
}
