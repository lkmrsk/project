using AnimeShop.Models;

namespace AnimeShop.Repositories.Interfaces;

public interface IAnimeSeriesRepository
{
    Task<List<AnimeSeries>> SearchAsync(string title, string? sort = null);
    Task<AnimeSeries?> GetByIdAsync(int id);
    Task AddAsync(AnimeSeries series);
    Task<bool> UpdateAsync(AnimeSeries series);
    Task<bool> HasProductsAsync(int id);
    Task<bool> DeleteAsync(int id);
}
