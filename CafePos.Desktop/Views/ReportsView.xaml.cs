using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace CafePos.Desktop.Views;

public partial class ReportsView : UserControl
{
    private bool _isInitialized;

    public ReportsView()
    {
        InitializeComponent();
        DpReportDate.SelectedDate = DateTime.Today;
        _isInitialized = true;

        Loaded += async (_, _) => await RefreshAsync();
    }

    public async Task RefreshAsync()
    {
        var date = DpReportDate.SelectedDate ?? DateTime.Today;
        var report = await App.ReportService.GetDailyReportAsync(date);

        TxtTotalRevenue.Text = $"{report.TotalRevenue:N2} ₺";
        TxtDiscountInfo.Text = $"Toplam İndirim: {report.TotalDiscount:N2} ₺";
        TxtOrderCount.Text = report.OrderCount.ToString();
        TxtOpenOrders.Text = $"Şu an açık masa: {report.OpenOrderCount}";
        TxtAvgBasket.Text = $"{report.AverageBasket:N2} ₺";
        TxtCashRevenue.Text = $"💵 Nakit: {report.CashRevenue:N2} ₺";
        TxtCardRevenue.Text = $"💳 Kart: {report.CardRevenue:N2} ₺";

        // Kategori bar grafiği
        CategoryBarsPanel.Children.Clear();
        TxtNoCategories.Visibility = report.CategorySales.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        foreach (var cat in report.CategorySales)
        {
            var container = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };

            var header = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
            header.Children.Add(new TextBlock
            {
                Text = $"{cat.CategoryName} ({cat.TotalQuantity} adet)",
                FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)FindResource("EspressoTextBrush")
            });
            var rightText = new TextBlock
            {
                Text = $"{cat.TotalRevenue:N2} ₺ (%{cat.Percentage:0.#})",
                FontWeight = FontWeights.Bold,
                Foreground = (Brush)FindResource("RoastMutedBrush"),
                HorizontalAlignment = HorizontalAlignment.Right
            };
            DockPanel.SetDock(rightText, Dock.Right);
            header.Children.Add(rightText);

            var barBrush = (Brush)FindResource("CaramelAccentBrush");
            try
            {
                barBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(cat.ColorHex));
            }
            catch { }

            var pb = new ProgressBar
            {
                Minimum = 0,
                Maximum = 100,
                Value = cat.Percentage,
                Height = 12,
                Foreground = barBrush,
                Background = (Brush)FindResource("LatteSurfaceBrush"),
                BorderThickness = new Thickness(0)
            };

            container.Children.Add(header);
            container.Children.Add(pb);
            CategoryBarsPanel.Children.Add(container);
        }

        DgTopProducts.ItemsSource = report.TopProducts;
        DgClosedOrders.ItemsSource = report.ClosedOrders;
    }

    private async void DpReportDate_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitialized) await RefreshAsync();
    }

    private async void BtnToday_Click(object sender, RoutedEventArgs e)
    {
        DpReportDate.SelectedDate = DateTime.Today;
        await RefreshAsync();
    }

    private async void BtnRefresh_Click(object sender, RoutedEventArgs e)
    {
        await RefreshAsync();
    }
}
