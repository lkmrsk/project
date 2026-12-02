using AnimeShop.Models;

namespace AnimeShop.Services.Interfaces;

public interface IAnimeSeriesService
{
    Task<bool> CanManageAsync(int? userId);
    Task<List<AnimeSeries>> SearchAsync(string? title, string? sort = null);
    Task<AnimeSeries?> GetByIdAsync(int id);
    Task CreateAsync(int userId, AnimeSeries series);
    Task UpdateAsync(int userId, AnimeSeries series);
    Task DeleteAsync(int userId, int id);
}
