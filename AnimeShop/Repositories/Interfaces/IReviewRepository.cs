using AnimeShop.Models;

namespace AnimeShop.Repositories.Interfaces;

public interface IReviewRepository
{
    Task<List<Review>> ForProductAsync(int productId);
    Task<Review?> FindOwnAsync(int id, int userId);
    Task<bool> CanAddAsync(int productId, int userId);
    Task AddAsync(Review review);
    Task<bool> UpdateAsync(int id, int userId, int rating, string? comment);
    Task<bool> RemoveAsync(int id, int productId, int? userId);
}
