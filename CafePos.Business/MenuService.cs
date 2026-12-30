using CafePos.DataAccess.Repositories;
using CafePos.Entities;

namespace CafePos.Business;

public class MenuService
{
    private readonly IProductRepository _productRepo;

    public MenuService(IProductRepository productRepo)
    {
        _productRepo = productRepo;
    }

    public Task<List<Category>> GetCategoriesAsync() => _productRepo.GetCategoriesAsync();

    public Task<List<Product>> GetProductsAsync(bool onlyActive = true) => _productRepo.GetProductsAsync(onlyActive);

    public async Task<int> AddProductAsync(Product product)
    {
        ValidateProduct(product);
        return await _productRepo.AddProductAsync(product);
    }

    public async Task UpdateProductAsync(Product product)
    {
        ValidateProduct(product);
        await _productRepo.UpdateProductAsync(product);
    }

    public Task ToggleActiveAsync(int productId, bool isActive)
        => _productRepo.ToggleActiveAsync(productId, isActive);

    private static void ValidateProduct(Product product)
    {
        if (string.IsNullOrWhiteSpace(product.Name))
            throw new ArgumentException("Ürün adı boş olamaz.");
        if (product.Price <= 0)
            throw new ArgumentException("Ürün fiyatı 0'dan büyük olmalıdır.");
        if (product.CategoryId <= 0)
            throw new ArgumentException("Lütfen bir kategori seçin.");
    }
}
