using CafePos.DataAccess.Repositories;
using CafePos.Entities;

namespace CafePos.Business;

public class PosService
{
    private readonly ITableRepository _tableRepo;
    private readonly IOrderRepository _orderRepo;

    public event Action? PosDataChanged;

    public PosService(ITableRepository tableRepo, IOrderRepository orderRepo)
    {
        _tableRepo = tableRepo;
        _orderRepo = orderRepo;
    }

    public void NotifyDataChanged() => PosDataChanged?.Invoke();

    public Task<List<DiningTable>> GetTablesAsync() => _tableRepo.GetAllWithActiveOrdersAsync();

    public Task<Order?> GetOpenOrderAsync(int tableId) => _orderRepo.GetOpenOrderByTableIdAsync(tableId);

    public async Task<Order> AddProductToTableAsync(int tableId, Product product, int quantity = 1, string? note = null)
    {
        if (quantity <= 0) throw new ArgumentException("Miktar 0'dan büyük olmalıdır.", nameof(quantity));

        var order = await _orderRepo.GetOpenOrderByTableIdAsync(tableId);
        int orderId;

        if (order == null)
        {
            orderId = await _orderRepo.CreateOrderAsync(tableId);
        }
        else
        {
            orderId = order.Id;
        }

        var initialKitchenStatus = product.SendToKitchen ? KitchenStatus.Pending : KitchenStatus.Served;
        await _orderRepo.AddOrderItemAsync(orderId, product.Id, quantity, product.Price, note, initialKitchenStatus);

        NotifyDataChanged();
        return (await _orderRepo.GetOrderByIdAsync(orderId))!;
    }

    public async Task<Order?> ChangeItemQuantityAsync(int tableId, int orderItemId, int newQuantity)
    {
        await _orderRepo.UpdateOrderItemQuantityAsync(orderItemId, newQuantity);
        var order = await _orderRepo.GetOpenOrderByTableIdAsync(tableId);

        // Eğer tüm ürünler silindiyse masayı tekrar boşalt
        if (order != null && order.Items.Count == 0)
        {
            await _orderRepo.CancelOrderAsync(order.Id, tableId);
            NotifyDataChanged();
            return null;
        }

        NotifyDataChanged();
        return order;
    }

    public async Task UpdateItemNoteAsync(int orderItemId, string? note)
    {
        await _orderRepo.UpdateOrderItemNoteAsync(orderItemId, note);
        NotifyDataChanged();
    }

    public async Task ApplyDiscountAsync(int orderId, decimal discountAmount)
    {
        await _orderRepo.RecalculateOrderTotalsAsync(orderId, Math.Max(0, discountAmount));
        NotifyDataChanged();
    }

    public async Task RequestBillAsync(int tableId)
    {
        await _tableRepo.UpdateStatusAsync(tableId, TableStatus.Billing);
        NotifyDataChanged();
    }

    public async Task MoveTableAsync(int fromTableId, int toTableId)
    {
        if (fromTableId == toTableId) return;

        var sourceOrder = await _orderRepo.GetOpenOrderByTableIdAsync(fromTableId)
            ?? throw new InvalidOperationException("Kaynak masada açık sipariş bulunamadı.");

        var targetOrder = await _orderRepo.GetOpenOrderByTableIdAsync(toTableId);
        if (targetOrder != null)
            throw new InvalidOperationException("Hedef masa şu anda dolu. Lütfen boş bir masa seçin.");

        await _orderRepo.MoveOrderToTableAsync(sourceOrder.Id, fromTableId, toTableId);
        NotifyDataChanged();
    }

    public async Task CompletePaymentAsync(int tableId, int orderId, PaymentMethod method, decimal cashAmount, decimal cardAmount, decimal discountAmount)
    {
        var order = await _orderRepo.GetOrderByIdAsync(orderId)
            ?? throw new InvalidOperationException("Sipariş bulunamadı.");

        if (order.Items.Count == 0)
            throw new InvalidOperationException("Boş sipariş için ödeme alınamaz.");

        var expectedTotal = Math.Max(0, order.SubTotal - Math.Clamp(discountAmount, 0, order.SubTotal));

        if (method == PaymentMethod.Cash)
        {
            cashAmount = expectedTotal;
            cardAmount = 0;
        }
        else if (method == PaymentMethod.Card)
        {
            cashAmount = 0;
            cardAmount = expectedTotal;
        }
        else
        {
            if (Math.Abs((cashAmount + cardAmount) - expectedTotal) > 0.01m)
                throw new InvalidOperationException($"Nakit ve kart toplamı ({cashAmount + cardAmount:N2} ₺), ödenecek tutara ({expectedTotal:N2} ₺) eşit olmalıdır.");
        }

        await _orderRepo.CompleteOrderPaymentAsync(orderId, tableId, method, cashAmount, cardAmount, discountAmount);
        NotifyDataChanged();
    }

    public async Task CancelOrderAsync(int tableId, int orderId)
    {
        await _orderRepo.CancelOrderAsync(orderId, tableId);
        NotifyDataChanged();
    }
}
