using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using CafePos.Entities;

namespace CafePos.Desktop.Views;

public partial class MenuManagementView : UserControl
{
    private List<Category> _categories = new();
    private List<Product> _allProducts = new();
    private Product? _editingProduct;

    public MenuManagementView()
    {
        InitializeComponent();
        Loaded += async (_, _) => await RefreshAsync();
    }

    public async Task RefreshAsync()
    {
        _categories = await App.MenuService.GetCategoriesAsync();
        _allProducts = await App.MenuService.GetProductsAsync(onlyActive: false);

        var filterList = new List<Category> { new() { Id = 0, Name = "Tüm Kategoriler" } };
        filterList.AddRange(_categories);
        CmbFilterCategory.ItemsSource = filterList;
        CmbFilterCategory.SelectedIndex = 0;

        CmbCategory.ItemsSource = _categories;
        if (_categories.Count > 0 && CmbCategory.SelectedIndex < 0)
            CmbCategory.SelectedIndex = 0;

        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var selectedCat = CmbFilterCategory.SelectedItem as Category;
        if (selectedCat == null || selectedCat.Id == 0)
        {
            DgProducts.ItemsSource = _allProducts;
        }
        else
        {
            DgProducts.ItemsSource = _allProducts.Where(p => p.CategoryId == selectedCat.Id).ToList();
        }
    }

    private void CmbFilterCategory_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyFilter();

    private void DgProducts_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DgProducts.SelectedItem is not Product p) return;
        _editingProduct = p;
        TxtFormTitle.Text = $"Ürünü Düzenle (#{p.Id})";
        CmbCategory.SelectedValue = p.CategoryId;
        TxtName.Text = p.Name;
        TxtPrice.Text = p.Price.ToString("0.##", CultureInfo.CurrentCulture);
        TxtIcon.Text = p.Icon;
        ChkActive.IsChecked = p.IsActive;
        ChkSendToKitchen.IsChecked = p.SendToKitchen;
        BtnSave.Content = "💾 Değişiklikleri Güncelle";
    }

    private void BtnNewProduct_Click(object sender, RoutedEventArgs e)
    {
        _editingProduct = null;
        DgProducts.SelectedItem = null;
        TxtFormTitle.Text = "Yeni Ürün Ekle";
        TxtName.Text = string.Empty;
        TxtPrice.Text = string.Empty;
        TxtIcon.Text = "☕";
        ChkActive.IsChecked = true;
        ChkSendToKitchen.IsChecked = true;
        BtnSave.Content = "💾 Yeni Ürünü Kaydet";
    }

    private async void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (CmbCategory.SelectedValue is not int categoryId)
            {
                MessageBox.Show("Lütfen bir kategori seçin.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var priceText = TxtPrice.Text.Trim().Replace(',', '.');
            if (!decimal.TryParse(priceText, NumberStyles.Any, CultureInfo.InvariantCulture, out var price) || price <= 0)
            {
                MessageBox.Show("Lütfen geçerli bir fiyat girin.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var product = new Product
            {
                Id = _editingProduct?.Id ?? 0,
                CategoryId = categoryId,
                Name = TxtName.Text.Trim(),
                Price = price,
                Icon = string.IsNullOrWhiteSpace(TxtIcon.Text) ? "☕" : TxtIcon.Text.Trim(),
                IsActive = ChkActive.IsChecked == true,
                SendToKitchen = ChkSendToKitchen.IsChecked == true
            };

            if (_editingProduct == null)
                await App.MenuService.AddProductAsync(product);
            else
                await App.MenuService.UpdateProductAsync(product);

            App.PosService.NotifyDataChanged();
            await RefreshAsync();
            BtnNewProduct_Click(sender, e);
            MessageBox.Show("Ürün başarıyla kaydedildi.", "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
