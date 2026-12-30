using CafePos.Entities;
using Dapper;

namespace CafePos.DataAccess.Repositories;

public interface IOrderRepository
{
    Task<Order?> GetOpenOrderByTableIdAsync(int tableId);
    Task<Order?> GetOrderByIdAsync(int orderId);
    Task<int> CreateOrderAsync(int tableId);
    Task<int> AddOrderItemAsync(int orderId, int productId, int quantity, decimal unitPrice, string? note, KitchenStatus initialStatus);
    Task UpdateOrderItemQuantityAsync(int orderItemId, int newQuantity);
    Task UpdateOrderItemNoteAsync(int orderItemId, string? note);
    Task DeleteOrderItemAsync(int orderItemId);
    Task RecalculateOrderTotalsAsync(int orderId, decimal? discountAmount = null);
    Task MoveOrderToTableAsync(int orderId, int fromTableId, int toTableId);
    Task CompleteOrderPaymentAsync(int orderId, int tableId, PaymentMethod method, decimal cashAmount, decimal cardAmount, decimal discountAmount);
    Task CancelOrderAsync(int orderId, int tableId);
    Task<List<KitchenTicketItem>> GetActiveKitchenItemsAsync();
    Task UpdateKitchenStatusAsync(int orderItemId, KitchenStatus newStatus);
    Task MarkAllOrderItemsKitchenStatusAsync(int orderId, KitchenStatus newStatus);
}

public class OrderRepository : IOrderRepository
{
    private readonly DbConnectionFactory _factory;

    public OrderRepository(DbConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<Order?> GetOpenOrderByTableIdAsync(int tableId)
    {
        const string orderSql = @"
SELECT o.Id, o.TableId, t.Name AS TableName, o.Status, o.OpenedAt, o.ClosedAt,
       o.SubTotal, o.DiscountAmount, o.TotalAmount, o.Note
FROM dbo.Orders o
INNER JOIN dbo.DiningTables t ON t.Id = o.TableId
WHERE o.TableId = @TableId AND o.Status = 0;";

        using var conn = _factory.CreateConnection();
        var order = await conn.QuerySingleOrDefaultAsync<Order>(orderSql, new { TableId = tableId });
        if (order == null) return null;

        order.Items = await GetOrderItemsInternalAsync(conn, order.Id);
        return order;
    }

    public async Task<Order?> GetOrderByIdAsync(int orderId)
    {
        const string orderSql = @"
SELECT o.Id, o.TableId, t.Name AS TableName, o.Status, o.OpenedAt, o.ClosedAt,
       o.SubTotal, o.DiscountAmount, o.TotalAmount, o.Note
FROM dbo.Orders o
INNER JOIN dbo.DiningTables t ON t.Id = o.TableId
WHERE o.Id = @OrderId;";

        using var conn = _factory.CreateConnection();
        var order = await conn.QuerySingleOrDefaultAsync<Order>(orderSql, new { OrderId = orderId });
        if (order == null) return null;

        order.Items = await GetOrderItemsInternalAsync(conn, order.Id);
        return order;
    }

    private static async Task<List<OrderItem>> GetOrderItemsInternalAsync(System.Data.IDbConnection conn, int orderId)
    {
        const string itemsSql = @"
SELECT oi.Id, oi.OrderId, oi.ProductId, p.Name AS ProductName, p.Icon AS ProductIcon,
       oi.Quantity, oi.UnitPrice, oi.Note, oi.KitchenStatus, oi.CreatedAt, oi.UpdatedAt
FROM dbo.OrderItems oi
INNER JOIN dbo.Products p ON p.Id = oi.ProductId
WHERE oi.OrderId = @OrderId
ORDER BY oi.CreatedAt, oi.Id;";

        return (await conn.QueryAsync<OrderItem>(itemsSql, new { OrderId = orderId })).ToList();
    }

    public async Task<int> CreateOrderAsync(int tableId)
    {
        const string sql = @"
INSERT INTO dbo.Orders (TableId, Status, OpenedAt, SubTotal, DiscountAmount, TotalAmount)
VALUES (@TableId, 0, GETDATE(), 0, 0, 0);
UPDATE dbo.DiningTables SET Status = 1 WHERE Id = @TableId;
SELECT CAST(SCOPE_IDENTITY() AS INT);";

        using var conn = _factory.CreateConnection();
        return await conn.ExecuteScalarAsync<int>(sql, new { TableId = tableId });
    }

    public async Task<int> AddOrderItemAsync(int orderId, int productId, int quantity, decimal unitPrice, string? note, KitchenStatus initialStatus)
    {
        using var conn = _factory.CreateConnection();
        conn.Open();

        // Aynı ürün, notsuz ve henüz Pending durumundaysa adedini artır
        if (string.IsNullOrWhiteSpace(note))
        {
            var existingId = await conn.ExecuteScalarAsync<int?>(@"
SELECT TOP 1 Id FROM dbo.OrderItems
WHERE OrderId = @OrderId AND ProductId = @ProductId AND KitchenStatus = @Status AND (Note IS NULL OR Note = '')",
                new { OrderId = orderId, ProductId = productId, Status = (int)initialStatus });

            if (existingId.HasValue)
            {
                await conn.ExecuteAsync(
                    "UPDATE dbo.OrderItems SET Quantity = Quantity + @Quantity, UpdatedAt = GETDATE() WHERE Id = @Id",
                    new { Id = existingId.Value, Quantity = quantity });
                await RecalculateOrderTotalsInternalAsync(conn, orderId, null);
                return existingId.Value;
            }
        }

        const string insertSql = @"
INSERT INTO dbo.OrderItems (OrderId, ProductId, Quantity, UnitPrice, Note, KitchenStatus, CreatedAt)
VALUES (@OrderId, @ProductId, @Quantity, @UnitPrice, @Note, @KitchenStatus, GETDATE());
SELECT CAST(SCOPE_IDENTITY() AS INT);";

        var itemId = await conn.ExecuteScalarAsync<int>(insertSql, new
        {
            OrderId = orderId,
            ProductId = productId,
            Quantity = quantity,
            UnitPrice = unitPrice,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            KitchenStatus = (int)initialStatus
        });

        await RecalculateOrderTotalsInternalAsync(conn, orderId, null);
        return itemId;
    }

    public async Task UpdateOrderItemQuantityAsync(int orderItemId, int newQuantity)
    {
        using var conn = _factory.CreateConnection();
        conn.Open();
        var orderId = await conn.ExecuteScalarAsync<int>("SELECT OrderId FROM dbo.OrderItems WHERE Id = @Id", new { Id = orderItemId });

        if (newQuantity <= 0)
        {
            await conn.ExecuteAsync("DELETE FROM dbo.OrderItems WHERE Id = @Id", new { Id = orderItemId });
        }
        else
        {
            await conn.ExecuteAsync(
                "UPDATE dbo.OrderItems SET Quantity = @Qty, UpdatedAt = GETDATE() WHERE Id = @Id",
                new { Id = orderItemId, Qty = newQuantity });
        }

        await RecalculateOrderTotalsInternalAsync(conn, orderId, null);
    }

    public async Task UpdateOrderItemNoteAsync(int orderItemId, string? note)
    {
        const string sql = "UPDATE dbo.OrderItems SET Note = @Note, UpdatedAt = GETDATE() WHERE Id = @Id";
        using var conn = _factory.CreateConnection();
        await conn.ExecuteAsync(sql, new { Id = orderItemId, Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim() });
    }

    public async Task DeleteOrderItemAsync(int orderItemId)
    {
        using var conn = _factory.CreateConnection();
        conn.Open();
        var orderId = await conn.ExecuteScalarAsync<int>("SELECT OrderId FROM dbo.OrderItems WHERE Id = @Id", new { Id = orderItemId });
        await conn.ExecuteAsync("DELETE FROM dbo.OrderItems WHERE Id = @Id", new { Id = orderItemId });
        await RecalculateOrderTotalsInternalAsync(conn, orderId, null);
    }

    public async Task RecalculateOrderTotalsAsync(int orderId, decimal? discountAmount = null)
    {
        using var conn = _factory.CreateConnection();
        conn.Open();
        await RecalculateOrderTotalsInternalAsync(conn, orderId, discountAmount);
    }

    private static async Task RecalculateOrderTotalsInternalAsync(System.Data.IDbConnection conn, int orderId, decimal? discountAmount)
    {
        var subTotal = await conn.ExecuteScalarAsync<decimal>(
            "SELECT ISNULL(SUM(Quantity * UnitPrice), 0) FROM dbo.OrderItems WHERE OrderId = @OrderId",
            new { OrderId = orderId });

        if (discountAmount.HasValue)
        {
            var clampedDiscount = Math.Clamp(discountAmount.Value, 0m, subTotal);
            await conn.ExecuteAsync(@"
UPDATE dbo.Orders
SET SubTotal = @SubTotal, DiscountAmount = @Discount, TotalAmount = @SubTotal - @Discount
WHERE Id = @OrderId",
                new { OrderId = orderId, SubTotal = subTotal, Discount = clampedDiscount });
        }
        else
        {
            await conn.ExecuteAsync(@"
UPDATE dbo.Orders
SET SubTotal = @SubTotal,
    DiscountAmount = CASE WHEN DiscountAmount > @SubTotal THEN @SubTotal ELSE DiscountAmount END,
    TotalAmount = @SubTotal - CASE WHEN DiscountAmount > @SubTotal THEN @SubTotal ELSE DiscountAmount END
WHERE Id = @OrderId",
                new { OrderId = orderId, SubTotal = subTotal });
        }
    }

    public async Task MoveOrderToTableAsync(int orderId, int fromTableId, int toTableId)
    {
        using var conn = _factory.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();

        await conn.ExecuteAsync(
            "UPDATE dbo.Orders SET TableId = @ToTableId WHERE Id = @OrderId",
            new { OrderId = orderId, ToTableId = toTableId }, tx);

        await conn.ExecuteAsync(
            "UPDATE dbo.DiningTables SET Status = 0 WHERE Id = @FromTableId",
            new { FromTableId = fromTableId }, tx);

        await conn.ExecuteAsync(
            "UPDATE dbo.DiningTables SET Status = 1 WHERE Id = @ToTableId",
            new { ToTableId = toTableId }, tx);

        tx.Commit();
    }

    public async Task CompleteOrderPaymentAsync(int orderId, int tableId, PaymentMethod method, decimal cashAmount, decimal cardAmount, decimal discountAmount)
    {
        using var conn = _factory.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();

        var subTotal = await conn.ExecuteScalarAsync<decimal>(
            "SELECT ISNULL(SUM(Quantity * UnitPrice), 0) FROM dbo.OrderItems WHERE OrderId = @OrderId",
            new { OrderId = orderId }, tx);

        var discount = Math.Clamp(discountAmount, 0m, subTotal);
        var total = subTotal - discount;

        await conn.ExecuteAsync(@"
UPDATE dbo.Orders
SET Status = 1,
    ClosedAt = GETDATE(),
    SubTotal = @SubTotal,
    DiscountAmount = @Discount,
    TotalAmount = @Total
WHERE Id = @OrderId",
            new { OrderId = orderId, SubTotal = subTotal, Discount = discount, Total = total }, tx);

        await conn.ExecuteAsync(@"
INSERT INTO dbo.Payments (OrderId, Method, CashAmount, CardAmount, TotalPaid, PaidAt)
VALUES (@OrderId, @Method, @CashAmount, @CardAmount, @TotalPaid, GETDATE())",
            new
            {
                OrderId = orderId,
                Method = (int)method,
                CashAmount = cashAmount,
                CardAmount = cardAmount,
                TotalPaid = total
            }, tx);

        // Kapanan siparişin mutfak kalemlerini de servis edildi işaretle
        await conn.ExecuteAsync(
            "UPDATE dbo.OrderItems SET KitchenStatus = 3, UpdatedAt = GETDATE() WHERE OrderId = @OrderId AND KitchenStatus < 3",
            new { OrderId = orderId }, tx);

        await conn.ExecuteAsync(
            "UPDATE dbo.DiningTables SET Status = 0 WHERE Id = @TableId",
            new { TableId = tableId }, tx);

        tx.Commit();
    }

    public async Task CancelOrderAsync(int orderId, int tableId)
    {
        using var conn = _factory.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();

        await conn.ExecuteAsync(
            "UPDATE dbo.Orders SET Status = 2, ClosedAt = GETDATE() WHERE Id = @OrderId",
            new { OrderId = orderId }, tx);

        await conn.ExecuteAsync(
            "UPDATE dbo.OrderItems SET KitchenStatus = 3, UpdatedAt = GETDATE() WHERE OrderId = @OrderId",
            new { OrderId = orderId }, tx);

        await conn.ExecuteAsync(
            "UPDATE dbo.DiningTables SET Status = 0 WHERE Id = @TableId",
            new { TableId = tableId }, tx);

        tx.Commit();
    }

    public async Task<List<KitchenTicketItem>> GetActiveKitchenItemsAsync()
    {
        const string sql = @"
SELECT
    oi.Id AS OrderItemId,
    oi.OrderId,
    o.TableId,
    t.Name AS TableName,
    t.Zone,
    p.Name AS ProductName,
    p.Icon AS ProductIcon,
    oi.Quantity,
    oi.Note,
    oi.KitchenStatus,
    oi.CreatedAt
FROM dbo.OrderItems oi
INNER JOIN dbo.Orders o ON o.Id = oi.OrderId
INNER JOIN dbo.DiningTables t ON t.Id = o.TableId
INNER JOIN dbo.Products p ON p.Id = oi.ProductId
WHERE o.Status = 0 AND oi.KitchenStatus < 3
ORDER BY oi.CreatedAt ASC, oi.Id ASC;";

        using var conn = _factory.CreateConnection();
        return (await conn.QueryAsync<KitchenTicketItem>(sql)).ToList();
    }

    public async Task UpdateKitchenStatusAsync(int orderItemId, KitchenStatus newStatus)
    {
        const string sql = "UPDATE dbo.OrderItems SET KitchenStatus = @Status, UpdatedAt = GETDATE() WHERE Id = @Id";
        using var conn = _factory.CreateConnection();
        await conn.ExecuteAsync(sql, new { Id = orderItemId, Status = (int)newStatus });
    }

    public async Task MarkAllOrderItemsKitchenStatusAsync(int orderId, KitchenStatus newStatus)
    {
        const string sql = "UPDATE dbo.OrderItems SET KitchenStatus = @Status, UpdatedAt = GETDATE() WHERE OrderId = @OrderId AND KitchenStatus < @Status";
        using var conn = _factory.CreateConnection();
        await conn.ExecuteAsync(sql, new { OrderId = orderId, Status = (int)newStatus });
    }
}
