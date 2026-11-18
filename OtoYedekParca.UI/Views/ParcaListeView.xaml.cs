using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;

namespace OtoYedekParca.UI.Views;
public partial class ParcaListeView : UserControl
{
    private Window? _hostWindow;

    public ParcaListeView()
    {
        InitializeComponent();
        Loaded += ParcaListeView_Loaded;
        Unloaded += ParcaListeView_Unloaded;
    }

    private void ParcaListeView_Loaded(object sender, RoutedEventArgs e)
    {
        _hostWindow = Window.GetWindow(this);
        if (_hostWindow != null)
        {
            _hostWindow.PreviewKeyDown -= HostWindow_PreviewKeyDown;
            _hostWindow.PreviewKeyDown += HostWindow_PreviewKeyDown;
        }

        Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
        {
            if (IsLoaded)
            {
                TxtBarkodOkut.Focus();
                TxtBarkodOkut.SelectAll();
            }
        }));
    }

    private void ParcaListeView_Unloaded(object sender, RoutedEventArgs e)
    {
        if (_hostWindow != null)
        {
            _hostWindow.PreviewKeyDown -= HostWindow_PreviewKeyDown;
            _hostWindow = null;
        }
    }

    private void HostWindow_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!IsLoaded || !IsVisible) return;
        HandleShortcutKey(e);
    }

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

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (!e.Handled)
        {
            HandleShortcutKey(e);
        }
    }

    private void HandleShortcutKey(KeyEventArgs e)
    {
        // F2: Barkod okutma kutusuna odaklan
        if (e.Key == Key.F2)
        {
            TxtBarkodOkut.Focus();
            TxtBarkodOkut.SelectAll();
            e.Handled = true;
        }
        // ESC: Aramayı temizle ve odaklan
        else if (e.Key == Key.Escape)
        {
            if (DataContext is ViewModels.ParcaListeViewModel vm)
            {
                vm.ListeFiltre = string.Empty;
            }
            TxtArama.Focus();
            e.Handled = true;
        }
        // F3 veya Ctrl+F: Aramaya odaklan ve tüm metni seç
        else if (e.Key == Key.F3 ||
                (e.Key == Key.F && Keyboard.Modifiers.HasFlag(ModifierKeys.Control)))
        {
            TxtArama.Focus();
            TxtArama.SelectAll();
            e.Handled = true;
        }
    }

    private async void TxtBarkodOkut_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter || e.Key == Key.Return)
        {
            e.Handled = true;
            BindingOperations.GetBindingExpression(TxtBarkodOkut, TextBox.TextProperty)?.UpdateSource();

            if (DataContext is ViewModels.ParcaListeViewModel vm)
            {
                if (string.IsNullOrWhiteSpace(vm.BarkodGiris) && !string.IsNullOrWhiteSpace(TxtBarkodOkut.Text))
                {
                    vm.BarkodGiris = TxtBarkodOkut.Text;
                }

                await vm.BarkodOkutCommand.ExecuteAsync(null);
            }

            await Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
            {
                if (IsLoaded)
                {
                    if (!TxtBarkodOkut.IsFocused)
                    {
                        TxtBarkodOkut.Focus();
                    }
                    if (string.IsNullOrEmpty(TxtBarkodOkut.Text))
                    {
                        TxtBarkodOkut.SelectAll();
                    }
                }
            }));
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
