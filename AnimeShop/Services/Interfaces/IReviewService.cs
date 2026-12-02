using AnimeShop.Models;

namespace AnimeShop.Services.Interfaces;

public interface IReviewService
{
    Task<List<Review>> ForProductAsync(int productId);
    Task<bool> CanAddAsync(int productId, int? userId);
    Task<Review?> FindOwnAsync(int id, int? userId);
    Task AddAsync(int productId, int? userId, int rating, string? comment);
    Task EditAsync(int id, int? userId, int rating, string? comment);
    Task RemoveAsync(int id, int productId, int? userId);
}
