using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using CafePos.Entities;

namespace CafePos.Desktop.Views;

public partial class TablesPosView : UserControl
{
    private List<DiningTable> _tables = new();
    private List<Category> _categories = new();
    private List<Product> _products = new();

    private string _selectedZone = "ALL";
    private int _selectedCategoryId = 0;
    private DiningTable? _activeTable;
    private Order? _activeOrder;

    public TablesPosView()
    {
        InitializeComponent();

        Loaded += async (_, _) =>
        {
            App.PosService.PosDataChanged += OnPosDataChanged;
            await LoadMenuAsync();
            await RefreshTablesAsync();
        };

        Unloaded += (_, _) =>
        {
            App.PosService.PosDataChanged -= OnPosDataChanged;
        };
    }

    private void OnPosDataChanged()
    {
        Dispatcher.InvokeAsync(async () =>
        {
            await RefreshTablesAsync();
            if (_activeTable != null && OrderEntryView.Visibility == Visibility.Visible)
            {
                await RefreshActiveOrderAsync();
            }
        });
    }

    public async Task RefreshAllAsync()
    {
        await LoadMenuAsync();
        await RefreshTablesAsync();
        if (_activeTable != null && OrderEntryView.Visibility == Visibility.Visible)
        {
            await RefreshActiveOrderAsync();
        }
    }

    private async Task LoadMenuAsync()
    {
        _categories = await App.MenuService.GetCategoriesAsync();
        _products = await App.MenuService.GetProductsAsync(onlyActive: true);
        RenderCategoryButtons();
        RenderProductCards();
    }

    public async Task RefreshTablesAsync()
    {
        _tables = await App.PosService.GetTablesAsync();

        TxtEmptyCount.Text = $"● Boş: {_tables.Count(t => t.Status == TableStatus.Empty)}";
        TxtOccupiedCount.Text = $"● Dolu: {_tables.Count(t => t.Status == TableStatus.Occupied)}";
        TxtBillingCount.Text = $"● Hesap: {_tables.Count(t => t.Status == TableStatus.Billing)}";

        RenderTableCards();
    }

    private void RenderTableCards()
    {
        TablesWrapPanel.Children.Clear();
        var filtered = _selectedZone == "ALL"
            ? _tables
            : _tables.Where(t => t.Zone.Equals(_selectedZone, StringComparison.OrdinalIgnoreCase)).ToList();

        foreach (var table in filtered)
        {
            TablesWrapPanel.Children.Add(BuildTableCard(table));
        }
    }

    private Border BuildTableCard(DiningTable table)
    {
        var (accentBrush, badgeBg, badgeFg) = table.Status switch
        {
            TableStatus.Empty => ((Brush)FindResource("SageGreenBrush"), (Brush)FindResource("SageLightBrush"), (Brush)FindResource("SageGreenBrush")),
            TableStatus.Occupied => ((Brush)FindResource("CaramelAccentBrush"), new SolidColorBrush(Color.FromRgb(248, 233, 222)), (Brush)FindResource("CaramelAccentBrush")),
            TableStatus.Billing => ((Brush)FindResource("AmberGoldBrush"), (Brush)FindResource("AmberLightBrush"), (Brush)FindResource("AmberGoldBrush")),
            _ => ((Brush)FindResource("RoastMutedBrush"), (Brush)FindResource("LatteSurfaceBrush"), (Brush)FindResource("RoastMutedBrush"))
        };

        var card = new Border
        {
            Style = (Style)FindResource("CafeCardStyle"),
            Width = 225,
            Height = 165,
            Margin = new Thickness(0, 0, 16, 16),
            Cursor = Cursors.Hand,
            Padding = new Thickness(0)
        };

        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(6) });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var topStripe = new Border
        {
            Background = accentBrush,
            CornerRadius = new CornerRadius(13, 13, 0, 0)
        };
        Grid.SetRow(topStripe, 0);
        root.Children.Add(topStripe);

        var body = new Grid { Margin = new Thickness(16, 12, 16, 14) };
        body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        // Üst satır: Masa adı + Durum rozeti
        var header = new DockPanel();
        var titleStack = new StackPanel();
        titleStack.Children.Add(new TextBlock
        {
            Text = table.Name,
            FontSize = 18,
            FontWeight = FontWeights.Bold,
            Foreground = (Brush)FindResource("EspressoTextBrush")
        });
        titleStack.Children.Add(new TextBlock
        {
            Text = $"{table.Zone} · {table.Capacity} Kişilik",
            FontSize = 12,
            Foreground = (Brush)FindResource("RoastMutedBrush")
        });
        header.Children.Add(titleStack);

        var badge = new Border
        {
            Background = badgeBg,
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(8, 3, 8, 3),
            VerticalAlignment = VerticalAlignment.Top,
            HorizontalAlignment = HorizontalAlignment.Right,
            Child = new TextBlock
            {
                Text = table.StatusText,
                Foreground = badgeFg,
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold
            }
        };
        DockPanel.SetDock(badge, Dock.Right);
        header.Children.Add(badge);
        Grid.SetRow(header, 0);
        body.Children.Add(header);

        // Orta satır: Hazır mutfak bildirimi varsa göster
        if (table.ReadyKitchenCount > 0)
        {
            var readyNotice = new Border
            {
                Background = (Brush)FindResource("SageLightBrush"),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(8, 3, 8, 3),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Left,
                Child = new TextBlock
                {
                    Text = $"🔔 {table.ReadyKitchenCount} ürün servise hazır!",
                    Foreground = (Brush)FindResource("SageGreenBrush"),
                    FontSize = 11.5,
                    FontWeight = FontWeights.Bold
                }
            };
            Grid.SetRow(readyNotice, 1);
            body.Children.Add(readyNotice);
        }

        // Alt satır: Süre ve Tutar
        var footer = new DockPanel { VerticalAlignment = VerticalAlignment.Bottom };
        footer.Children.Add(new TextBlock
        {
            Text = table.Status == TableStatus.Empty ? "Sipariş aç →" : $"⏱ {table.DurationText}",
            FontSize = 12.5,
            Foreground = (Brush)FindResource("RoastMutedBrush"),
            VerticalAlignment = VerticalAlignment.Center
        });

        var totalText = new TextBlock
        {
            Text = table.ActiveTotal > 0 ? $"{table.ActiveTotal:N2} ₺" : "0,00 ₺",
            FontSize = 18,
            FontWeight = FontWeights.Bold,
            Foreground = table.ActiveTotal > 0 ? (Brush)FindResource("CaramelAccentBrush") : (Brush)FindResource("RoastMutedBrush"),
            HorizontalAlignment = HorizontalAlignment.Right
        };
        DockPanel.SetDock(totalText, Dock.Right);
        footer.Children.Add(totalText);
        Grid.SetRow(footer, 2);
        body.Children.Add(footer);

        Grid.SetRow(body, 1);
        root.Children.Add(body);
        card.Child = root;

        card.MouseLeftButtonUp += async (_, _) => await OpenTableAsync(table);
        return card;
    }

    private async Task OpenTableAsync(DiningTable table)
    {
        _activeTable = table;
        TablesGridView.Visibility = Visibility.Collapsed;
        OrderEntryView.Visibility = Visibility.Visible;

        await LoadMenuAsync();
        await RefreshActiveOrderAsync();
    }

    private async Task RefreshActiveOrderAsync()
    {
        if (_activeTable == null) return;

        // Güncel masa durumunu al
        var freshTable = _tables.FirstOrDefault(t => t.Id == _activeTable.Id) ?? _activeTable;
        _activeTable = freshTable;
        _activeOrder = await App.PosService.GetOpenOrderAsync(_activeTable.Id);

        TxtSelectedTableName.Text = $"{_activeTable.Name} ({_activeTable.Zone})";
        TxtSelectedTableStatus.Text = _activeTable.StatusText;

        if (_activeOrder == null || _activeOrder.Items.Count == 0)
        {
            TxtOrderMeta.Text = "Yeni adisyon — ürün seçerek başlayın";
            OrderItemsPanel.Children.Clear();
            EmptyOrderHint.Visibility = Visibility.Visible;
            TxtOrderSubTotal.Text = "0,00 ₺";
            TxtOrderDiscount.Text = "0,00 ₺";
            TxtOrderTotal.Text = "0,00 ₺";
            SetOrderActionButtonsEnabled(false);
            return;
        }

        TxtOrderMeta.Text = $"Adisyon #{_activeOrder.Id} · Açılış: {_activeOrder.OpenedAt:HH:mm}";
        EmptyOrderHint.Visibility = Visibility.Collapsed;
        OrderItemsPanel.Children.Clear();

        foreach (var item in _activeOrder.Items)
        {
            OrderItemsPanel.Children.Add(BuildOrderItemRow(item));
        }

        TxtOrderSubTotal.Text = $"{_activeOrder.SubTotal:N2} ₺";
        TxtOrderDiscount.Text = _activeOrder.DiscountAmount > 0 ? $"-{_activeOrder.DiscountAmount:N2} ₺" : "0,00 ₺";
        TxtOrderTotal.Text = $"{_activeOrder.TotalAmount:N2} ₺";
        SetOrderActionButtonsEnabled(true);
    }

    private void SetOrderActionButtonsEnabled(bool enabled)
    {
        BtnRequestBill.IsEnabled = enabled;
        BtnMoveTable.IsEnabled = enabled;
        BtnCancelOrder.IsEnabled = enabled;
        BtnPayOrder.IsEnabled = enabled;
    }

    private Border BuildOrderItemRow(OrderItem item)
    {
        var border = new Border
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

        var left = new StackPanel();
        left.Children.Add(new TextBlock
        {
            Text = $"{item.ProductIcon} {item.ProductName}",
            FontWeight = FontWeights.SemiBold,
            FontSize = 13.5,
            Foreground = (Brush)FindResource("EspressoTextBrush"),
            TextWrapping = TextWrapping.Wrap
        });

        var subRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 0) };
        subRow.Children.Add(new TextBlock
        {
            Text = $"{item.UnitPrice:N2} ₺ · ",
            FontSize = 11.5,
            Foreground = (Brush)FindResource("RoastMutedBrush")
        });
        subRow.Children.Add(new TextBlock
        {
            Text = item.KitchenStatusText,
            FontSize = 11.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = item.KitchenStatus switch
            {
                KitchenStatus.Ready => (Brush)FindResource("SageGreenBrush"),
                KitchenStatus.Preparing => (Brush)FindResource("AmberGoldBrush"),
                KitchenStatus.Pending => (Brush)FindResource("TerracottaRedBrush"),
                _ => (Brush)FindResource("RoastMutedBrush")
            }
        });
        left.Children.Add(subRow);

        if (!string.IsNullOrWhiteSpace(item.Note))
        {
            left.Children.Add(new TextBlock
            {
                Text = $"📝 {item.Note}",
                FontSize = 11.5,
                FontStyle = FontStyles.Italic,
                Foreground = (Brush)FindResource("TerracottaRedBrush"),
                Margin = new Thickness(0, 2, 0, 0)
            });
        }
        Grid.SetColumn(left, 0);

        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

        var btnNote = new Button
        {
            Content = "📝",
            ToolTip = "Mutfak notu ekle",
            Style = (Style)FindResource("SecondaryButtonStyle"),
            Padding = new Thickness(6, 4, 6, 4),
            Margin = new Thickness(4, 0, 6, 0),
            FontSize = 12
        };
        btnNote.Click += async (_, _) => await EditItemNoteAsync(item);

        var btnMinus = new Button
        {
            Content = "−",
            Style = (Style)FindResource("SecondaryButtonStyle"),
            Width = 28,
            Height = 28,
            Padding = new Thickness(0)
        };
        btnMinus.Click += async (_, _) =>
        {
            if (_activeTable != null)
                await App.PosService.ChangeItemQuantityAsync(_activeTable.Id, item.Id, item.Quantity - 1);
        };

        var txtQty = new TextBlock
        {
            Text = item.Quantity.ToString(),
            Width = 26,
            TextAlignment = TextAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            FontWeight = FontWeights.Bold,
            FontSize = 14,
            Foreground = (Brush)FindResource("EspressoTextBrush")
        };

        var btnPlus = new Button
        {
            Content = "+",
            Style = (Style)FindResource("SecondaryButtonStyle"),
            Width = 28,
            Height = 28,
            Padding = new Thickness(0)
        };
        btnPlus.Click += async (_, _) =>
        {
            if (_activeTable != null)
                await App.PosService.ChangeItemQuantityAsync(_activeTable.Id, item.Id, item.Quantity + 1);
        };

        var txtLineTotal = new TextBlock
        {
            Text = $"{item.LineTotal:N2} ₺",
            Width = 74,
            TextAlignment = TextAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            FontWeight = FontWeights.Bold,
            FontSize = 13.5,
            Foreground = (Brush)FindResource("EspressoTextBrush"),
            Margin = new Thickness(6, 0, 0, 0)
        };

        right.Children.Add(btnNote);
        right.Children.Add(btnMinus);
        right.Children.Add(txtQty);
        right.Children.Add(btnPlus);
        right.Children.Add(txtLineTotal);
        Grid.SetColumn(right, 1);

        grid.Children.Add(left);
        grid.Children.Add(right);
        border.Child = grid;
        return border;
    }

    private void RenderCategoryButtons()
    {
        CategoriesPanel.Children.Clear();

        var allBtn = new Button
        {
            Content = "✨ Tümü",
            Style = (Style)FindResource(_selectedCategoryId == 0 ? "PrimaryButtonStyle" : "SecondaryButtonStyle"),
            Margin = new Thickness(0, 0, 8, 0)
        };
        allBtn.Click += (_, _) =>
        {
            _selectedCategoryId = 0;
            RenderCategoryButtons();
            RenderProductCards();
        };
        CategoriesPanel.Children.Add(allBtn);

        foreach (var cat in _categories)
        {
            var btn = new Button
            {
                Content = $"{cat.Icon} {cat.Name}",
                Style = (Style)FindResource(_selectedCategoryId == cat.Id ? "PrimaryButtonStyle" : "SecondaryButtonStyle"),
                Margin = new Thickness(0, 0, 8, 0)
            };
            var catId = cat.Id;
            btn.Click += (_, _) =>
            {
                _selectedCategoryId = catId;
                RenderCategoryButtons();
                RenderProductCards();
            };
            CategoriesPanel.Children.Add(btn);
        }
    }

    private void RenderProductCards()
    {
        ProductsWrapPanel.Children.Clear();
        var search = TxtProductSearch.Text.Trim();

        var filtered = _products.Where(p =>
            (_selectedCategoryId == 0 || p.CategoryId == _selectedCategoryId) &&
            (string.IsNullOrEmpty(search) || p.Name.Contains(search, StringComparison.OrdinalIgnoreCase)));

        foreach (var product in filtered)
        {
            var card = new Border
            {
                Style = (Style)FindResource("CafeCardStyle"),
                Width = 172,
                Height = 122,
                Margin = new Thickness(0, 0, 12, 12),
                Padding = new Thickness(14),
                Cursor = Cursors.Hand
            };

            var stack = new Grid();
            stack.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            stack.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            stack.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var iconTxt = new TextBlock { Text = product.Icon, FontSize = 24 };
            Grid.SetRow(iconTxt, 0);

            var nameTxt = new TextBlock
            {
                Text = product.Name,
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)FindResource("EspressoTextBrush"),
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 4)
            };
            Grid.SetRow(nameTxt, 1);

            var priceTxt = new TextBlock
            {
                Text = $"{product.Price:N2} ₺",
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = (Brush)FindResource("CaramelAccentBrush")
            };
            Grid.SetRow(priceTxt, 2);

            stack.Children.Add(iconTxt);
            stack.Children.Add(nameTxt);
            stack.Children.Add(priceTxt);
            card.Child = stack;

            var p = product;
            card.MouseLeftButtonUp += async (_, _) =>
            {
                if (_activeTable == null) return;
                await App.PosService.AddProductToTableAsync(_activeTable.Id, p, 1);
            };

            ProductsWrapPanel.Children.Add(card);
        }
    }

    private async Task EditItemNoteAsync(OrderItem item)
    {
        var dialog = new Window
        {
            Title = $"Mutfak Notu — {item.ProductName}",
            Width = 380,
            Height = 200,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = Window.GetWindow(this),
            ResizeMode = ResizeMode.NoResize,
            Background = (Brush)FindResource("CreamBgBrush")
        };

        var panel = new StackPanel { Margin = new Thickness(20) };
        panel.Children.Add(new TextBlock
        {
            Text = "Mutfak / Barista Notu (örn: Yulaf sütlü, az şekerli, buzsuz):",
            Foreground = (Brush)FindResource("EspressoTextBrush"),
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 8),
            TextWrapping = TextWrapping.Wrap
        });

        var tb = new TextBox
        {
            Text = item.Note ?? string.Empty,
            Style = (Style)FindResource("CafeTextBoxStyle"),
            Margin = new Thickness(0, 0, 0, 14)
        };
        panel.Children.Add(tb);

        var btnSave = new Button
        {
            Content = "Notu Kaydet",
            Style = (Style)FindResource("PrimaryButtonStyle")
        };
        btnSave.Click += (_, _) => { dialog.DialogResult = true; dialog.Close(); };
        panel.Children.Add(btnSave);

        dialog.Content = panel;
        if (dialog.ShowDialog() == true)
        {
            await App.PosService.UpdateItemNoteAsync(item.Id, tb.Text);
        }
    }

    private void ZoneFilter_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button clicked || clicked.Tag is not string zone) return;
        _selectedZone = zone;

        foreach (var child in ZoneFilterPanel.Children.OfType<Button>())
        {
            child.Style = (Style)FindResource(child == clicked ? "PrimaryButtonStyle" : "SecondaryButtonStyle");
        }

        RenderTableCards();
    }

    private void BtnBackToTables_Click(object sender, RoutedEventArgs e)
    {
        _activeTable = null;
        _activeOrder = null;
        OrderEntryView.Visibility = Visibility.Collapsed;
        TablesGridView.Visibility = Visibility.Visible;
    }

    private void TxtProductSearch_TextChanged(object sender, TextChangedEventArgs e) => RenderProductCards();

    private async void BtnRequestBill_Click(object sender, RoutedEventArgs e)
    {
        if (_activeTable == null) return;
        await App.PosService.RequestBillAsync(_activeTable.Id);
        MessageBox.Show($"{_activeTable.Name} için hesap istendi olarak işaretlendi.", "Hesap İste", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private async void BtnMoveTable_Click(object sender, RoutedEventArgs e)
    {
        if (_activeTable == null || _activeOrder == null) return;

        var emptyTables = _tables.Where(t => t.Status == TableStatus.Empty && t.Id != _activeTable.Id).ToList();
        if (emptyTables.Count == 0)
        {
            MessageBox.Show("Taşınabilecek boş masa bulunmuyor.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var dialog = new Window
        {
            Title = $"{_activeTable.Name} — Masa Taşı",
            Width = 340,
            Height = 200,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = Window.GetWindow(this),
            ResizeMode = ResizeMode.NoResize,
            Background = (Brush)FindResource("CreamBgBrush")
        };

        var panel = new StackPanel { Margin = new Thickness(20) };
        panel.Children.Add(new TextBlock
        {
            Text = "Siparişi taşımak istediğiniz boş masayı seçin:",
            FontWeight = FontWeights.SemiBold,
            Foreground = (Brush)FindResource("EspressoTextBrush"),
            Margin = new Thickness(0, 0, 0, 10)
        });

        var cmb = new ComboBox
        {
            ItemsSource = emptyTables,
            DisplayMemberPath = "Name",
            SelectedIndex = 0,
            Height = 36,
            Margin = new Thickness(0, 0, 0, 16)
        };
        panel.Children.Add(cmb);

        var btnMove = new Button { Content = "⇄ Masayı Taşı", Style = (Style)FindResource("PrimaryButtonStyle") };
        btnMove.Click += (_, _) => { dialog.DialogResult = true; dialog.Close(); };
        panel.Children.Add(btnMove);

        dialog.Content = panel;
        if (dialog.ShowDialog() == true && cmb.SelectedItem is DiningTable target)
        {
            try
            {
                await App.PosService.MoveTableAsync(_activeTable.Id, target.Id);
                _activeTable = target;
                await RefreshTablesAsync();
                await RefreshActiveOrderAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private async void BtnCancelOrder_Click(object sender, RoutedEventArgs e)
    {
        if (_activeTable == null || _activeOrder == null) return;

        var confirm = MessageBox.Show(
            $"{_activeTable.Name} üzerindeki #{_activeOrder.Id} numaralı siparişi iptal etmek istediğinize emin misiniz?",
            "Sipariş İptali",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (confirm == MessageBoxResult.Yes)
        {
            await App.PosService.CancelOrderAsync(_activeTable.Id, _activeOrder.Id);
            BtnBackToTables_Click(sender, e);
        }
    }

    private async void BtnPayOrder_Click(object sender, RoutedEventArgs e)
    {
        if (_activeTable == null || _activeOrder == null) return;

        var dialog = new PaymentDialog(_activeOrder)
        {
            Owner = Window.GetWindow(this)
        };

        if (dialog.ShowDialog() == true)
        {
            try
            {
                await App.PosService.CompletePaymentAsync(
                    _activeTable.Id,
                    _activeOrder.Id,
                    dialog.SelectedMethod,
                    dialog.CashAmount,
                    dialog.CardAmount,
                    dialog.DiscountAmount);

                MessageBox.Show(
                    $"{_activeTable.Name} ödemesi alındı ve masa kapatıldı.",
                    "Ödeme Tamamlandı",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                BtnBackToTables_Click(sender, e);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ödeme Hatası", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
