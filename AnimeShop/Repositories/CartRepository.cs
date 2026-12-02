using AnimeShop.Data;
using AnimeShop.Models;
using AnimeShop.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AnimeShop.Repositories;

public class CartRepository(AnimeShopContext context) : ICartRepository
{
    public Task<long> GetCountAsync(int userId) => context.CartItems
        .Where(item => item.UserId == userId).SumAsync(item => (long)item.Quantity);

    public Task<List<CartItem>> GetAsync(int userId) => context.CartItems.AsNoTracking()
        .Where(item => item.UserId == userId)
        .Include(item => item.Product)
        .OrderBy(item => item.AddedAt).ThenBy(item => item.Id)
        .ToListAsync();

    public Task SaveQuantityAsync(int userId, int productId, int quantity, bool add) =>
        WriteAsync(userId, async () =>
        {
            var item = await context.CartItems.SingleOrDefaultAsync(
                item => item.UserId == userId && item.ProductId == productId);
            if (!add && item is null)
                throw new KeyNotFoundException();

            var matchingProducts = await context.Products.FromSqlInterpolated(
                $"""SELECT * FROM "Products" WHERE "Id" = {productId} FOR SHARE""")
                .AsNoTracking().ToListAsync();
            var product = matchingProducts.SingleOrDefault();
            if (product is null || !product.IsActive)
                throw new CartConflictException("Товар сейчас недоступен.");

            long requestedQuantity = add ? (long)(item?.Quantity ?? 0) + quantity : quantity;
            if (requestedQuantity > product.StockQuantity)
                throw new CartConflictException($"Доступный остаток: {product.StockQuantity}.");

            if (item is null)
            {
                context.CartItems.Add(new CartItem
                {
                    UserId = userId,
                    ProductId = productId,
                    Quantity = (int)requestedQuantity
                });
            }
            else
            {
                item.Quantity = (int)requestedQuantity;
            }

            return await context.SaveChangesAsync();
        });

    public async Task<bool> RemoveAsync(int userId, int productId) =>
        await WriteAsync(userId, () => context.CartItems
            .Where(item => item.UserId == userId && item.ProductId == productId)
            .ExecuteDeleteAsync()) == 1;

    public Task ClearAsync(int userId) => WriteAsync(userId, () => context.CartItems
        .Where(item => item.UserId == userId).ExecuteDeleteAsync());

    private async Task<int> WriteAsync(int userId, Func<Task<int>> write)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();
        // Записи одной корзины изменяются последовательно, в том числе при первом добавлении.
        var activeUsers = await context.Database.SqlQuery<int>(
            $"""SELECT "Id" AS "Value" FROM "Users" WHERE "Id" = {userId} AND "IsActive" FOR UPDATE""")
            .ToListAsync();
        if (activeUsers.Count == 0)
            throw new UnauthorizedAccessException();

        int changed = await write();
        await transaction.CommitAsync();
        return changed;
    }
}
