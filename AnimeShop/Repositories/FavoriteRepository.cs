using AnimeShop.Data;
using AnimeShop.Models;
using AnimeShop.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AnimeShop.Repositories;

public class FavoriteRepository(AnimeShopContext context) : IFavoriteRepository
{
    public Task<List<Favorite>> GetAsync(int userId) => context.Favorites.AsNoTracking()
        .Where(item => item.UserId == userId)
        .Include(item => item.Product)
        .OrderByDescending(item => item.AddedAt).ThenBy(item => item.ProductId)
        .ToListAsync();

    public async Task<bool> AddAsync(int userId, int productId)
    {
        int inserted = await context.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "Favorites" ("UserId", "ProductId", "AddedAt")
            SELECT u."Id", p."Id", now()
            FROM "Users" AS u CROSS JOIN "Products" AS p
            WHERE u."Id" = {userId} AND u."IsActive" AND p."Id" = {productId} AND p."IsActive"
            FOR SHARE OF u, p
            ON CONFLICT ("UserId", "ProductId") DO NOTHING
            """);

        return inserted == 1 || await context.Favorites.AnyAsync(
            item => item.UserId == userId && item.ProductId == productId);
    }

    public async Task<bool> RemoveAsync(int userId, int productId) =>
        await context.Favorites.Where(item => item.UserId == userId && item.ProductId == productId)
            .ExecuteDeleteAsync() == 1;
}
