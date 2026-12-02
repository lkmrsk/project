using AnimeShop.Models;

namespace AnimeShop.Services.Interfaces;

public interface IFavoriteService
{
    Task<List<Favorite>> GetAsync(int? userId);
    Task<bool> AddAsync(int? userId, int productId);
    Task<bool> RemoveAsync(int? userId, int productId);
}
