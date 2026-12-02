using AnimeShop.Data;
using AnimeShop.Models;
using AnimeShop.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AnimeShop.Repositories;

public class ReviewRepository(AnimeShopContext context) : IReviewRepository
{
    public Task<List<Review>> ForProductAsync(int productId) => context.Reviews.AsNoTracking()
        .Where(review => review.ProductId == productId).Include(review => review.User)
        .OrderByDescending(review => review.CreatedAt).ThenByDescending(review => review.Id).ToListAsync();

    public Task<Review?> FindOwnAsync(int id, int userId) => context.Reviews.AsNoTracking()
        .SingleOrDefaultAsync(review => review.Id == id && review.UserId == userId);

    public Task<bool> CanAddAsync(int productId, int userId) => context.Products.AnyAsync(product =>
        product.Id == productId && product.IsActive &&
        !product.Reviews.Any(review => review.UserId == userId) &&
        product.OrderItems.Any(item => item.Order.UserId == userId && item.Order.Delivery != null &&
                                      item.Order.Delivery.Status == OrderOptions.Delivered));

    public async Task AddAsync(Review review)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();
        var users = await context.Database.SqlQuery<int>($"""
            SELECT "Id" AS "Value" FROM "Users" WHERE "Id" = {review.UserId} AND "IsActive" FOR UPDATE
            """).ToListAsync();
        if (users.Count == 0)
            throw new UnauthorizedAccessException();

        if (!await CanAddAsync(review.ProductId, review.UserId))
            throw new ReviewConflictException("Отзыв можно оставить после получения товара, один раз для каждого товара.");

        context.Reviews.Add(review);
        await context.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public async Task<bool> UpdateAsync(int id, int userId, int rating, string? comment) =>
        await context.Reviews.Where(review => review.Id == id && review.UserId == userId)
            .ExecuteUpdateAsync(update => update.SetProperty(review => review.Rating, rating)
                .SetProperty(review => review.Comment, comment)) == 1;

    public async Task<bool> RemoveAsync(int id, int productId, int? userId) =>
        await context.Reviews.Where(review => review.Id == id && review.ProductId == productId && (!userId.HasValue || review.UserId == userId.Value))
            .ExecuteDeleteAsync() == 1;
}
