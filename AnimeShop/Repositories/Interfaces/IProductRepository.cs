using AnimeShop.Models;

namespace AnimeShop.Repositories.Interfaces;

public interface IProductRepository
{
    Task<ProductPage> SearchAsync(ProductQuery query, bool includeInactive, int? sellerId);
    Task<Product?> GetByIdAsync(int id);
    Task AddAsync(Product product);
    Task<bool> UpdateAsync(Product product);
    Task<bool> HasOrdersAsync(int id);
    Task<bool> DeleteAsync(int id);
}
