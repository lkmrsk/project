using AnimeShop.Models;

namespace AnimeShop.Services.Interfaces;

public interface ICartService
{
    Task<(IReadOnlyList<CartItem> Items, decimal Total)> GetAsync(int? userId);
    Task<long> GetCountAsync(int userId);
    Task AddAsync(int? userId, int productId, int quantity);
    Task UpdateAsync(int? userId, int productId, int quantity);
    Task RemoveAsync(int? userId, int productId);
    Task ClearAsync(int? userId);
}
