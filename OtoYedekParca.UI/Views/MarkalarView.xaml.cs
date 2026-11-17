using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace OtoYedekParca.UI.Views;

public partial class MarkalarView : UserControl
{
    public MarkalarView()
    {
        InitializeComponent();
    }

    private void BrandLogoImage_ImageFailed(object sender, ExceptionRoutedEventArgs e)
    {
        if (sender is Image img && img.Parent is Grid parentGrid)
        {
            img.Visibility = Visibility.Collapsed;
            var fallback = parentGrid.Children.OfType<TextBlock>().FirstOrDefault();
            if (fallback != null)
            {
                fallback.Visibility = Visibility.Visible;
            }
        }
    }

    private void OzetButton_Unchecked(object sender, RoutedEventArgs e)
    {
        if (DataContext is ViewModels.MarkalarViewModel vm)
        {
            vm.IsStokDegeriGizli = true;
        }
    }
}
