
using AnimeShop.Models;

namespace AnimeShop.Services.Interfaces;

public interface ICategoryService
{
    Task<bool> CanManageAsync(int? userId);

    Task<List<Category>> GetAllAsync();

    Task<Category?> GetByIdAsync(int id);

    Task<Category> CreateAsync(
        int currentUserId,
        string name,
        string? description);

    Task UpdateAsync(
        int currentUserId,
        int id,
        string name,
        string? description);

    Task DeleteAsync(
        int currentUserId,
        int id);
}
