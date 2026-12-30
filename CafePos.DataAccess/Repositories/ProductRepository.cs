using CafePos.Entities;
using Dapper;

namespace CafePos.DataAccess.Repositories;

public interface IProductRepository
{
    Task<List<Category>> GetCategoriesAsync();
    Task<List<Product>> GetProductsAsync(bool onlyActive = true);
    Task<int> AddProductAsync(Product product);
    Task UpdateProductAsync(Product product);
    Task ToggleActiveAsync(int productId, bool isActive);
}

public class ProductRepository : IProductRepository
{
    private readonly DbConnectionFactory _factory;

    public ProductRepository(DbConnectionFactory factory)
    {
        _factory = factory;
    }

    public async Task<List<Category>> GetCategoriesAsync()
    {
        const string sql = "SELECT Id, Name, Icon, ColorHex, DisplayOrder FROM dbo.Categories ORDER BY DisplayOrder, Name";
        using var conn = _factory.CreateConnection();
        return (await conn.QueryAsync<Category>(sql)).ToList();
    }

    public async Task<List<Product>> GetProductsAsync(bool onlyActive = true)
    {
        var sql = @"
SELECT p.Id, p.CategoryId, c.Name AS CategoryName, p.Name, p.Price, p.Icon, p.IsActive, p.SendToKitchen
FROM dbo.Products p
INNER JOIN dbo.Categories c ON c.Id = p.CategoryId " +
(onlyActive ? "WHERE p.IsActive = 1 " : "") +
"ORDER BY c.DisplayOrder, p.Name;";

        using var conn = _factory.CreateConnection();
        return (await conn.QueryAsync<Product>(sql)).ToList();
    }

    public async Task<int> AddProductAsync(Product product)
    {
        const string sql = @"
INSERT INTO dbo.Products (CategoryId, Name, Price, Icon, IsActive, SendToKitchen)
VALUES (@CategoryId, @Name, @Price, @Icon, @IsActive, @SendToKitchen);
SELECT CAST(SCOPE_IDENTITY() AS INT);";

        using var conn = _factory.CreateConnection();
        return await conn.ExecuteScalarAsync<int>(sql, product);
    }

    public async Task UpdateProductAsync(Product product)
    {
        const string sql = @"
UPDATE dbo.Products
SET CategoryId = @CategoryId,
    Name = @Name,
    Price = @Price,
    Icon = @Icon,
    IsActive = @IsActive,
    SendToKitchen = @SendToKitchen
WHERE Id = @Id;";

        using var conn = _factory.CreateConnection();
        await conn.ExecuteAsync(sql, product);
    }

    public async Task ToggleActiveAsync(int productId, bool isActive)
    {
        const string sql = "UPDATE dbo.Products SET IsActive = @IsActive WHERE Id = @Id";
        using var conn = _factory.CreateConnection();
        await conn.ExecuteAsync(sql, new { Id = productId, IsActive = isActive });
    }
}
