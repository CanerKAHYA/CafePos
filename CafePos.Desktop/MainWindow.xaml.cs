using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using CafePos.Desktop.Views;

namespace CafePos.Desktop;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer _clockTimer;
    private readonly DispatcherTimer _badgeTimer;
    private KitchenWindow? _kitchenWindow;

    public MainWindow()
    {
        InitializeComponent();

        TxtDbInfo.Text = $"{App.ConnectionFactory.ServerName} · {App.ConnectionFactory.DatabaseName}";
        UpdateClock();

        _clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _clockTimer.Tick += (_, _) => UpdateClock();
        _clockTimer.Start();

        _badgeTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        _badgeTimer.Tick += async (_, _) => await UpdateKitchenBadgeAsync();
        _badgeTimer.Start();

        App.PosService.PosDataChanged += () => Dispatcher.InvokeAsync(UpdateKitchenBadgeAsync);

        Loaded += async (_, _) => await UpdateKitchenBadgeAsync();
        Closed += (_, _) =>
        {
            _clockTimer.Stop();
            _badgeTimer.Stop();
            _kitchenWindow?.Close();
        };
    }

    private void UpdateClock()
    {
        TxtClock.Text = DateTime.Now.ToString("dd MMMM yyyy, dddd · HH:mm:ss");
    }

    private async Task UpdateKitchenBadgeAsync()
    {
        try
        {
            var pending = await App.KitchenService.GetPendingCountAsync();
            TxtKitchenBadge.Text = pending.ToString();
            KitchenBadgeBorder.Visibility = pending > 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch { }
    }

    private void SwitchView(UserControl targetView, Button activeNavButton, string title)
    {
        ViewTables.Visibility = Visibility.Collapsed;
        ViewKitchen.Visibility = Visibility.Collapsed;
        ViewReports.Visibility = Visibility.Collapsed;
        ViewMenu.Visibility = Visibility.Collapsed;

        targetView.Visibility = Visibility.Visible;
        TxtPageTitle.Text = title;

        var transparent = Brushes.Transparent;
        var activeBrush = (Brush)FindResource("CaramelAccentBrush");

        BtnNavTables.Background = transparent;
        BtnNavKitchen.Background = transparent;
        BtnNavReports.Background = transparent;
        BtnNavMenu.Background = transparent;

        activeNavButton.Background = activeBrush;
    }

    private async void NavTables_Click(object sender, RoutedEventArgs e)
    {
        SwitchView(ViewTables, BtnNavTables, "Masalar & Hızlı Sipariş");
        await ViewTables.RefreshAllAsync();
    }

    private async void NavKitchen_Click(object sender, RoutedEventArgs e)
    {
        SwitchView(ViewKitchen, BtnNavKitchen, "Mutfak Ekranı (KDS) — Canlı Senkronizasyon");
        await ViewKitchen.RefreshAsync();
    }

    private async void NavReports_Click(object sender, RoutedEventArgs e)
    {
        SwitchView(ViewReports, BtnNavReports, "Günlük Ciro & Satış Raporları");
        await ViewReports.RefreshAsync();
    }

    private async void NavMenu_Click(object sender, RoutedEventArgs e)
    {
        SwitchView(ViewMenu, BtnNavMenu, "Menü & Ürün Yönetimi");
        await ViewMenu.RefreshAsync();
    }

    private void BtnOpenKitchenWindow_Click(object sender, RoutedEventArgs e)
    {
        if (_kitchenWindow == null || !_kitchenWindow.IsLoaded)
        {
            _kitchenWindow = new KitchenWindow();
            _kitchenWindow.Closed += (_, _) => _kitchenWindow = null;
            _kitchenWindow.Show();
        }
        else
        {
            _kitchenWindow.Activate();
        }
    }

    private async void BtnGlobalRefresh_Click(object sender, RoutedEventArgs e)
    {
        await UpdateKitchenBadgeAsync();
        if (ViewTables.Visibility == Visibility.Visible) await ViewTables.RefreshAllAsync();
        else if (ViewKitchen.Visibility == Visibility.Visible) await ViewKitchen.RefreshAsync();
        else if (ViewReports.Visibility == Visibility.Visible) await ViewReports.RefreshAsync();
        else if (ViewMenu.Visibility == Visibility.Visible) await ViewMenu.RefreshAsync();
    }
}
