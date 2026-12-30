using CafePos.DataAccess.Repositories;
using CafePos.Entities;

namespace CafePos.Business;

public class KitchenService
{
    private readonly IOrderRepository _orderRepo;
    private readonly PosService _posService;

    public KitchenService(IOrderRepository orderRepo, PosService posService)
    {
        _orderRepo = orderRepo;
        _posService = posService;
    }

    public async Task<List<KitchenTicketGroup>> GetActiveTicketsAsync()
    {
        var items = await _orderRepo.GetActiveKitchenItemsAsync();

        return items
            .GroupBy(x => new { x.OrderId, x.TableId, x.TableName, x.Zone })
            .Select(g => new KitchenTicketGroup
            {
                OrderId = g.Key.OrderId,
                TableId = g.Key.TableId,
                TableName = g.Key.TableName,
                Zone = g.Key.Zone,
                OldestItemAt = g.Min(x => x.CreatedAt),
                Items = g.OrderBy(x => x.KitchenStatus).ThenBy(x => x.CreatedAt).ToList()
            })
            .OrderBy(g => g.OldestItemAt)
            .ToList();
    }

    public async Task<int> GetPendingCountAsync()
    {
        var items = await _orderRepo.GetActiveKitchenItemsAsync();
        return items.Count(i => i.KitchenStatus is KitchenStatus.Pending or KitchenStatus.Preparing);
    }

    public async Task AdvanceItemStatusAsync(int orderItemId, KitchenStatus currentStatus)
    {
        var nextStatus = currentStatus switch
        {
            KitchenStatus.Pending => KitchenStatus.Preparing,
            KitchenStatus.Preparing => KitchenStatus.Ready,
            KitchenStatus.Ready => KitchenStatus.Served,
            _ => KitchenStatus.Served
        };

        await _orderRepo.UpdateKitchenStatusAsync(orderItemId, nextStatus);
        _posService.NotifyDataChanged();
    }

    public async Task MarkOrderReadyAsync(int orderId)
    {
        await _orderRepo.MarkAllOrderItemsKitchenStatusAsync(orderId, KitchenStatus.Ready);
        _posService.NotifyDataChanged();
    }

    public async Task MarkOrderServedAsync(int orderId)
    {
        await _orderRepo.MarkAllOrderItemsKitchenStatusAsync(orderId, KitchenStatus.Served);
        _posService.NotifyDataChanged();
    }
}
