using AnimeShop.Models;

namespace AnimeShop.Repositories.Interfaces;

public interface IFavoriteRepository
{
    Task<List<Favorite>> GetAsync(int userId);
    Task<bool> AddAsync(int userId, int productId);
    Task<bool> RemoveAsync(int userId, int productId);
}
