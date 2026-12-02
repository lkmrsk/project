using AnimeShop.Models;

namespace AnimeShop.Repositories.Interfaces;

public interface ICartRepository
{
    Task<List<CartItem>> GetAsync(int userId);
    Task<long> GetCountAsync(int userId);
    Task SaveQuantityAsync(int userId, int productId, int quantity, bool add);
    Task<bool> RemoveAsync(int userId, int productId);
    Task ClearAsync(int userId);
}
