using AnimeShop.Data;
using AnimeShop.Models;
using AnimeShop.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AnimeShop.Repositories;

public class AnimeSeriesRepository(AnimeShopContext context) : IAnimeSeriesRepository
{
    public Task<List<AnimeSeries>> SearchAsync(string title, string? sort = null)
    {
        var query = context.AnimeSeries.AsNoTracking();
        if (title.Length > 0)
        {
            var escaped = title.Replace("!", "!!").Replace("%", "!%").Replace("_", "!_");
            var pattern = $"%{escaped}%";
            query = query.Where(series => EF.Functions.ILike(series.Title, pattern, "!"));
        }

        var ordered = sort switch
        {
            "popular" => query.OrderByDescending(series => series.ProductAnimes.Where(link => link.Product.IsActive)
                .Sum(link => link.Product.OrderItems.Sum(item => (long)item.Quantity))),
            "new" => query.OrderByDescending(series => series.ReleaseYear ?? 0),
            _ => query.OrderBy(series => series.Title)
        };

        return ordered.ThenBy(series => series.Title).ThenBy(series => series.Id).ToListAsync();
    }

    public Task<AnimeSeries?> GetByIdAsync(int id)
    {
        return context.AnimeSeries.AsNoTracking().SingleOrDefaultAsync(series => series.Id == id);
    }

    public async Task AddAsync(AnimeSeries series)
    {
        context.AnimeSeries.Add(series);
        await context.SaveChangesAsync();
    }

    public async Task<bool> UpdateAsync(AnimeSeries series)
    {
        int affectedRows = await context.AnimeSeries
            .Where(item => item.Id == series.Id)
            .ExecuteUpdateAsync(update => update
                .SetProperty(item => item.Title, series.Title)
                .SetProperty(item => item.Description, series.Description)
                .SetProperty(item => item.ReleaseYear, series.ReleaseYear)
                .SetProperty(item => item.Genre, series.Genre)
                .SetProperty(item => item.ImageUrl, series.ImageUrl));
        return affectedRows == 1;
    }

    public Task<bool> HasProductsAsync(int id)
    {
        return context.ProductAnimes.AnyAsync(link => link.AnimeSeriesId == id);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        try
        {
            int affectedRows = await context.AnimeSeries
                .Where(series => series.Id == id)
                .ExecuteDeleteAsync();
            return affectedRows == 1;
        }
        catch (PostgresException ex) when (
            ex.SqlState == PostgresErrorCodes.ForeignKeyViolation &&
            ex.ConstraintName == "FK_ProductAnimes_AnimeSeries_AnimeSeriesId")
        {
            throw new AnimeSeriesInUseException(ex);
        }
    }
}
