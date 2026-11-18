using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace OtoYedekParca.UI.Views;

public partial class SatisRaporView : UserControl
{
    public SatisRaporView()
    {
        InitializeComponent();
    }

    private void RaporDataGridRow_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left) return;

        // Aksiyon butonlarına çift tıklanmışsa satır çift tıklama olayını tetikleme
        var dep = e.OriginalSource as DependencyObject;
        while (dep != null && dep is not DataGridRow)
        {
            if (dep is Button) return;
            dep = VisualTreeHelper.GetParent(dep);
        }

        if (sender is DataGridRow row && DataContext is ViewModels.SatisRaporViewModel vm)
        {
            if (vm.UrunDuzenleCommand.CanExecute(row.Item))
            {
                vm.UrunDuzenleCommand.Execute(row.Item);
            }
        }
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
