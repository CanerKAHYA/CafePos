namespace CafePos.Entities;

public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Icon { get; set; } = "☕";
    public string ColorHex { get; set; } = "#6F4E37";
    public int DisplayOrder { get; set; }
}

public class Product
{
    public int Id { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string Icon { get; set; } = "☕";
    public bool IsActive { get; set; } = true;
    public bool SendToKitchen { get; set; } = true;
}

public class DiningTable
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Zone { get; set; } = "Salon";
    public int Capacity { get; set; } = 4;
    public TableStatus Status { get; set; } = TableStatus.Empty;

    // Join ile hesaplanan anlık alanlar
    public int? ActiveOrderId { get; set; }
    public decimal ActiveTotal { get; set; }
    public DateTime? OpenedAt { get; set; }
    public int ReadyKitchenCount { get; set; }

    public string StatusText => Status switch
    {
        TableStatus.Empty => "Boş",
        TableStatus.Occupied => "Dolu",
        TableStatus.Billing => "Hesap İstendi",
        _ => "Bilinmiyor"
    };

    public string DurationText
    {
        get
        {
            if (OpenedAt == null || Status == TableStatus.Empty) return "Müsait";
            var span = DateTime.Now - OpenedAt.Value;
            if (span.TotalHours >= 1) return $"{(int)span.TotalHours} sa {span.Minutes} dk";
            return $"{Math.Max(1, (int)span.TotalMinutes)} dk";
        }
    }
}

public class Order
{
    public int Id { get; set; }
    public int TableId { get; set; }
    public string TableName { get; set; } = string.Empty;
    public OrderStatus Status { get; set; } = OrderStatus.Open;
    public DateTime OpenedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public decimal SubTotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public string? Note { get; set; }
    public List<OrderItem> Items { get; set; } = new();
}

public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string ProductIcon { get; set; } = "☕";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal => Quantity * UnitPrice;
    public string? Note { get; set; }
    public KitchenStatus KitchenStatus { get; set; } = KitchenStatus.Pending;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public string KitchenStatusText => KitchenStatus switch
    {
        KitchenStatus.Pending => "Bekliyor",
        KitchenStatus.Preparing => "Hazırlanıyor",
        KitchenStatus.Ready => "Hazır",
        KitchenStatus.Served => "Servis Edildi",
        _ => "-"
    };
}

public class Payment
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public PaymentMethod Method { get; set; }
    public decimal CashAmount { get; set; }
    public decimal CardAmount { get; set; }
    public decimal TotalPaid { get; set; }
    public DateTime PaidAt { get; set; }
}

public class KitchenTicketItem
{
    public int OrderItemId { get; set; }
    public int OrderId { get; set; }
    public int TableId { get; set; }
    public string TableName { get; set; } = string.Empty;
    public string Zone { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string ProductIcon { get; set; } = "☕";
    public int Quantity { get; set; }
    public string? Note { get; set; }
    public KitchenStatus KitchenStatus { get; set; }
    public DateTime CreatedAt { get; set; }

    public string ElapsedText
    {
        get
        {
            var mins = Math.Max(0, (int)(DateTime.Now - CreatedAt).TotalMinutes);
            return mins == 0 ? "Az önce" : $"{mins} dk önce";
        }
    }

    public string StatusText => KitchenStatus switch
    {
        KitchenStatus.Pending => "Bekliyor",
        KitchenStatus.Preparing => "Hazırlanıyor",
        KitchenStatus.Ready => "Hazır",
        KitchenStatus.Served => "Servis Edildi",
        _ => "-"
    };
}

public class KitchenTicketGroup
{
    public int OrderId { get; set; }
    public int TableId { get; set; }
    public string TableName { get; set; } = string.Empty;
    public string Zone { get; set; } = string.Empty;
    public DateTime OldestItemAt { get; set; }
    public List<KitchenTicketItem> Items { get; set; } = new();

    public string ElapsedText
    {
        get
        {
            var mins = Math.Max(0, (int)(DateTime.Now - OldestItemAt).TotalMinutes);
            return mins == 0 ? "Yeni Sipariş" : $"{mins} dk bekliyor";
        }
    }

    public bool IsUrgent => (DateTime.Now - OldestItemAt).TotalMinutes >= 10;
}

public class DailyRevenueReport
{
    public DateTime ReportDate { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal CashRevenue { get; set; }
    public decimal CardRevenue { get; set; }
    public decimal TotalDiscount { get; set; }
    public int OrderCount { get; set; }
    public int OpenOrderCount { get; set; }
    public decimal AverageBasket => OrderCount > 0 ? TotalRevenue / OrderCount : 0m;
    public List<CategorySalesItem> CategorySales { get; set; } = new();
    public List<TopProductItem> TopProducts { get; set; } = new();
    public List<ClosedOrderSummary> ClosedOrders { get; set; } = new();
}

public class CategorySalesItem
{
    public string CategoryName { get; set; } = string.Empty;
    public string ColorHex { get; set; } = "#6F4E37";
    public int TotalQuantity { get; set; }
    public decimal TotalRevenue { get; set; }
    public double Percentage { get; set; }
}

public class TopProductItem
{
    public string ProductName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public int TotalQuantity { get; set; }
    public decimal TotalRevenue { get; set; }
}

public class ClosedOrderSummary
{
    public int OrderId { get; set; }
    public string TableName { get; set; } = string.Empty;
    public DateTime ClosedAt { get; set; }
    public decimal TotalAmount { get; set; }
    public PaymentMethod PaymentMethod { get; set; }

    public string PaymentMethodText => PaymentMethod switch
    {
        PaymentMethod.Cash => "Nakit",
        PaymentMethod.Card => "Kredi Kartı",
        PaymentMethod.Mixed => "Nakit + Kart",
        _ => "-"
    };
}
