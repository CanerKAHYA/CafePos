using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using CafePos.Entities;

namespace CafePos.Desktop.Views;

public partial class KitchenView : UserControl
{
    private readonly DispatcherTimer _syncTimer;

    public KitchenView()
    {
        InitializeComponent();

        _syncTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        _syncTimer.Tick += async (_, _) => await RefreshAsync();

        Loaded += async (_, _) =>
        {
            App.PosService.PosDataChanged += OnPosDataChanged;
            _syncTimer.Start();
            await RefreshAsync();
        };

        Unloaded += (_, _) =>
        {
            App.PosService.PosDataChanged -= OnPosDataChanged;
            _syncTimer.Stop();
        };
    }

    private void OnPosDataChanged()
    {
        Dispatcher.InvokeAsync(async () => await RefreshAsync());
    }

    public async Task RefreshAsync()
    {
        try
        {
            var tickets = await App.KitchenService.GetActiveTicketsAsync();
            var allItems = tickets.SelectMany(t => t.Items).ToList();

            TxtPendingBadge.Text = $"🔴 Bekleyen: {allItems.Count(i => i.KitchenStatus == KitchenStatus.Pending)}";
            TxtPreparingBadge.Text = $"🟠 Hazırlanan: {allItems.Count(i => i.KitchenStatus == KitchenStatus.Preparing)}";
            TxtReadyBadge.Text = $"🟢 Hazır: {allItems.Count(i => i.KitchenStatus == KitchenStatus.Ready)}";
            TxtLastSync.Text = $"Son senkronizasyon: {DateTime.Now:HH:mm:ss}";

            TicketsPanel.Children.Clear();
            EmptyStatePanel.Visibility = tickets.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

            foreach (var ticket in tickets)
            {
                TicketsPanel.Children.Add(BuildTicketCard(ticket));
            }
        }
        catch
        {
            // Sessiz yeniden deneme
        }
    }

    private Border BuildTicketCard(KitchenTicketGroup ticket)
    {
        var card = new Border
        {
            Style = (Style)FindResource("CafeCardStyle"),
            Width = 330,
            Margin = new Thickness(0, 0, 16, 16),
            Padding = new Thickness(0)
        };

        var root = new StackPanel();

        // Üst başlık şeridi
        var headerBg = ticket.IsUrgent
            ? (Brush)FindResource("TerracottaRedBrush")
            : (Brush)FindResource("SidebarBgBrush");

        var header = new Border
        {
            Background = headerBg,
            CornerRadius = new CornerRadius(13, 13, 0, 0),
            Padding = new Thickness(16, 12, 16, 12)
        };

        var headerGrid = new Grid();
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var titleStack = new StackPanel();
        titleStack.Children.Add(new TextBlock
        {
            Text = $"{ticket.TableName} ({ticket.Zone})",
            Foreground = Brushes.White,
            FontSize = 16,
            FontWeight = FontWeights.Bold
        });
        titleStack.Children.Add(new TextBlock
        {
            Text = $"Adisyon #{ticket.OrderId}",
            Foreground = new SolidColorBrush(Color.FromRgb(235, 220, 208)),
            FontSize = 12
        });
        Grid.SetColumn(titleStack, 0);

        var timeBadge = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(45, 255, 255, 255)),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(10, 4, 10, 4),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = $"⏱ {ticket.ElapsedText}",
                Foreground = Brushes.White,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold
            }
        };
        Grid.SetColumn(timeBadge, 1);

        headerGrid.Children.Add(titleStack);
        headerGrid.Children.Add(timeBadge);
        header.Child = headerGrid;
        root.Children.Add(header);

        // Ürün kalemleri
        var itemsPanel = new StackPanel { Margin = new Thickness(14, 12, 14, 8) };
        foreach (var item in ticket.Items)
        {
            itemsPanel.Children.Add(BuildTicketItemRow(item));
        }
        root.Children.Add(itemsPanel);

        // Alt toplu aksiyon butonları
        var footer = new Border
        {
            BorderBrush = (Brush)FindResource("CardBorderBrush"),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(14, 10, 14, 12)
        };

        var btnGrid = new Grid();
        btnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        btnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
        btnGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var btnAllReady = new Button
        {
            Content = "✓ Tümü Hazır",
            Style = (Style)FindResource("SecondaryButtonStyle"),
            Padding = new Thickness(8, 7, 8, 7)
        };
        btnAllReady.Click += async (_, _) => await App.KitchenService.MarkOrderReadyAsync(ticket.OrderId);
        Grid.SetColumn(btnAllReady, 0);

        var btnAllServed = new Button
        {
            Content = "🍽 Servis Edildi",
            Style = (Style)FindResource("SuccessButtonStyle"),
            Padding = new Thickness(8, 7, 8, 7),
            FontSize = 13
        };
        btnAllServed.Click += async (_, _) => await App.KitchenService.MarkOrderServedAsync(ticket.OrderId);
        Grid.SetColumn(btnAllServed, 2);

        btnGrid.Children.Add(btnAllReady);
        btnGrid.Children.Add(btnAllServed);
        footer.Child = btnGrid;
        root.Children.Add(footer);

        card.Child = root;
        return card;
    }

    private Border BuildTicketItemRow(KitchenTicketItem item)
    {
        var (badgeBg, badgeFg, actionLabel) = item.KitchenStatus switch
        {
            KitchenStatus.Pending => ((Brush)FindResource("TerracottaLightBrush"), (Brush)FindResource("TerracottaRedBrush"), "Başla ▶"),
            KitchenStatus.Preparing => ((Brush)FindResource("AmberLightBrush"), (Brush)FindResource("AmberGoldBrush"), "Hazır ✓"),
            KitchenStatus.Ready => ((Brush)FindResource("SageLightBrush"), (Brush)FindResource("SageGreenBrush"), "Servis 🍽"),
            _ => ((Brush)FindResource("LatteSurfaceBrush"), (Brush)FindResource("RoastMutedBrush"), "-")
        };

        var rowBorder = new Border
        {
            Background = (Brush)FindResource("CreamBgBrush"),
            BorderBrush = (Brush)FindResource("CardBorderBrush"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(10, 8, 10, 8),
            Margin = new Thickness(0, 0, 0, 8)
        };

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var infoStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        infoStack.Children.Add(new TextBlock
        {
            Text = $"{item.Quantity}x {item.ProductIcon} {item.ProductName}",
            FontWeight = FontWeights.SemiBold,
            FontSize = 14,
            Foreground = (Brush)FindResource("EspressoTextBrush"),
            TextWrapping = TextWrapping.Wrap
        });

        if (!string.IsNullOrWhiteSpace(item.Note))
        {
            infoStack.Children.Add(new TextBlock
            {
                Text = $"📝 {item.Note}",
                FontSize = 12,
                FontStyle = FontStyles.Italic,
                Foreground = (Brush)FindResource("TerracottaRedBrush"),
                Margin = new Thickness(0, 2, 0, 0),
                TextWrapping = TextWrapping.Wrap
            });
        }

        var statusPill = new Border
        {
            Background = badgeBg,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(7, 2, 7, 2),
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 4, 0, 0),
            Child = new TextBlock
            {
                Text = $"{item.StatusText} · {item.ElapsedText}",
                Foreground = badgeFg,
                FontSize = 11,
                FontWeight = FontWeights.SemiBold
            }
        };
        infoStack.Children.Add(statusPill);
        Grid.SetColumn(infoStack, 0);

        var btnAction = new Button
        {
            Content = actionLabel,
            Style = (Style)FindResource("SecondaryButtonStyle"),
            Padding = new Thickness(10, 6, 10, 6),
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 0, 0)
        };
        btnAction.Click += async (_, _) => await App.KitchenService.AdvanceItemStatusAsync(item.OrderItemId, item.KitchenStatus);
        Grid.SetColumn(btnAction, 1);

        grid.Children.Add(infoStack);
        grid.Children.Add(btnAction);
        rowBorder.Child = grid;
        return rowBorder;
    }

    private async void BtnRefresh_Click(object sender, RoutedEventArgs e)
    {
        await RefreshAsync();
    }
}
