using System.Windows;
using OtoYedekParca.Core.Results;
using OtoYedekParca.Service.Interfaces;

namespace OtoYedekParca.UI.Views;

public partial class YeniMarkaWindow : Window
{
    private readonly IBrandService _brandService;
    private int? _editBrandId;

    public YeniMarkaWindow(IBrandService brandService)
    {
        InitializeComponent();
        _brandService = brandService;
        Loaded += (_, _) => MarkaAdiTextBox.Focus();
    }

    public void SetEditMode(int brandId, string currentName)
    {
        _editBrandId = brandId;
        Title = "Marka Adını Düzenle";
        HeaderTitle.Text = "Marka Adını Düzenle";
        HeaderSubtitle.Text = "Mevcut araç markasının adını güncelleyin.";
        MarkaAdiTextBox.Text = currentName;
        MarkaAdiTextBox.SelectAll();
    }

    private void Vazgec_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private async void Kaydet_Click(object sender, RoutedEventArgs e)
    {
        var markaAdi = MarkaAdiTextBox.Text?.Trim();
        if (string.IsNullOrWhiteSpace(markaAdi))
        {
            MessageBox.Show("Lütfen bir marka adı girin.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
            MarkaAdiTextBox.Focus();
            return;
        }

        if (_editBrandId.HasValue)
        {
            var updateResult = await _brandService.UpdateBrandAsync(_editBrandId.Value, markaAdi);
            if (updateResult.IsSuccess)
            {
                MessageBox.Show($"Marka adı '{markaAdi}' olarak güncellendi.", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
                Close();
            }
            else
            {
                MessageBox.Show(updateResult.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        else
        {
            var createResult = await _brandService.CreateBrandAsync(markaAdi);
            if (createResult.IsSuccess)
            {
                MessageBox.Show($"'{markaAdi}' markası başarıyla eklendi.", "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
                Close();
            }
            else
            {
                MessageBox.Show(createResult.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
