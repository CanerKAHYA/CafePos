using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using CafePos.Entities;

namespace CafePos.Desktop.Views;

public partial class PaymentDialog : Window
{
    private readonly Order _order;
    private bool _isLoaded;

    public PaymentMethod SelectedMethod { get; private set; } = PaymentMethod.Cash;
    public decimal DiscountAmount { get; private set; }
    public decimal CashAmount { get; private set; }
    public decimal CardAmount { get; private set; }

    public PaymentDialog(Order order)
    {
        InitializeComponent();
        _order = order;

        TxtTitle.Text = $"{order.TableName} — Ödeme Al";
        TxtOrderInfo.Text = $"Adisyon #{order.Id} · Açılış: {order.OpenedAt:HH:mm}";
        TxtSubTotal.Text = $"{order.SubTotal:N2} ₺";
        TxtDiscount.Text = order.DiscountAmount.ToString("0.##", CultureInfo.CurrentCulture);
        TxtCashReceived.Text = order.TotalAmount.ToString("0.##", CultureInfo.CurrentCulture);

        _isLoaded = true;
        Recalculate();
    }

    private decimal ParseDecimal(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return 0m;
        var normalized = text.Trim().Replace(',', '.');
        return decimal.TryParse(normalized, NumberStyles.Any, CultureInfo.InvariantCulture, out var val) ? Math.Max(0, val) : 0m;
    }

    private void Recalculate()
    {
        if (!_isLoaded) return;

        var discount = Math.Clamp(ParseDecimal(TxtDiscount.Text), 0, _order.SubTotal);
        var finalTotal = Math.Max(0, _order.SubTotal - discount);

        DiscountAmount = discount;
        TxtFinalTotal.Text = $"{finalTotal:N2} ₺";

        if (RbCash.IsChecked == true)
        {
            SelectedMethod = PaymentMethod.Cash;
            var received = ParseDecimal(TxtCashReceived.Text);
            var change = Math.Max(0, received - finalTotal);
            TxtChange.Text = $"{change:N2} ₺";
            CashAmount = finalTotal;
            CardAmount = 0;
        }
        else if (RbCard.IsChecked == true)
        {
            SelectedMethod = PaymentMethod.Card;
            CashAmount = 0;
            CardAmount = finalTotal;
        }
        else
        {
            SelectedMethod = PaymentMethod.Mixed;
            var mixedCash = Math.Clamp(ParseDecimal(TxtMixedCash.Text), 0, finalTotal);
            var mixedCard = Math.Max(0, finalTotal - mixedCash);
            CashAmount = mixedCash;
            CardAmount = mixedCard;
            TxtMixedCard.Text = mixedCard.ToString("N2", CultureInfo.CurrentCulture);
        }
    }

    private void OnAmountInputChanged(object sender, TextChangedEventArgs e) => Recalculate();

    private void OnMixedCashChanged(object sender, TextChangedEventArgs e) => Recalculate();

    private void OnMethodChanged(object sender, RoutedEventArgs e)
    {
        if (!_isLoaded) return;

        PanelCash.Visibility = RbCash.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PanelCard.Visibility = RbCard.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PanelMixed.Visibility = RbMixed.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;

        Recalculate();
    }

    private void BtnExactCash_Click(object sender, RoutedEventArgs e)
    {
        var finalTotal = Math.Max(0, _order.SubTotal - DiscountAmount);
        TxtCashReceived.Text = finalTotal.ToString("0.##", CultureInfo.CurrentCulture);
        Recalculate();
    }

    private void BtnQuickCash_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string tag)
        {
            TxtCashReceived.Text = tag;
            Recalculate();
        }
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void BtnConfirm_Click(object sender, RoutedEventArgs e)
    {
        Recalculate();
        DialogResult = true;
        Close();
    }
}
