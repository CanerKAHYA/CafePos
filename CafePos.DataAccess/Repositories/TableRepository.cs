using CafePos.Entities;
using Dapper;

namespace CafePos.DataAccess.Repositories;

public interface ITableRepository
{
    Task<List<DiningTable>> GetAllWithActiveOrdersAsync();
    Task<DiningTable?> GetByIdAsync(int tableId);
    Task UpdateStatusAsync(int tableId, TableStatus status);
}

public class TableRepository : ITableRepository
{
    private readonly DbConnectionFactory _factory;

    public TableRepository(DbConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<List<DiningTable>> GetAllWithActiveOrdersAsync()
    {
        const string sql = @"
SELECT
    t.Id,
    t.Name,
    t.Zone,
    t.Capacity,
    t.Status,
    o.Id AS ActiveOrderId,
    ISNULL(o.TotalAmount, 0) AS ActiveTotal,
    o.OpenedAt,
    (SELECT COUNT(*) FROM dbo.OrderItems oi WHERE oi.OrderId = o.Id AND oi.KitchenStatus = 2) AS ReadyKitchenCount
FROM dbo.DiningTables t
LEFT JOIN dbo.Orders o ON o.TableId = t.Id AND o.Status = 0
ORDER BY t.Id;";

        using var conn = _factory.CreateConnection();
        var result = await conn.QueryAsync<DiningTable>(sql);
        return result.ToList();
    }

    public async Task<DiningTable?> GetByIdAsync(int tableId)
    {
        const string sql = "SELECT Id, Name, Zone, Capacity, Status FROM dbo.DiningTables WHERE Id = @TableId";
        using var conn = _factory.CreateConnection();
        return await conn.QuerySingleOrDefaultAsync<DiningTable>(sql, new { TableId = tableId });
    }

    public async Task UpdateStatusAsync(int tableId, TableStatus status)
    {
        const string sql = "UPDATE dbo.DiningTables SET Status = @Status WHERE Id = @TableId";
        using var conn = _factory.CreateConnection();
        await conn.ExecuteAsync(sql, new { TableId = tableId, Status = (int)status });
    }
}
