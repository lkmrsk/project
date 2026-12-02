using AnimeShop.Models;

namespace AnimeShop.Services.Interfaces;

public interface IProductService
{
    Task<bool> CanCreateAsync(int? userId);
    Task<bool> CanManageAsync(int? userId, Product product);
    Task<ProductPage> SearchAsync(ProductQuery query, int? userId, bool management);
    Task<Product?> GetAsync(int? userId, int id, bool forManagement = false);
    Task CreateAsync(int? userId, Product product);
    Task UpdateAsync(int? userId, int id, Product product);
    Task DeleteAsync(int? userId, int id);
}
