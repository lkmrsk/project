using AnimeShop.Models;
using AnimeShop.Repositories.Interfaces;
using AnimeShop.Services.Interfaces;

namespace AnimeShop.Services;

public class ReviewService(IReviewRepository repository, IUserService users) : IReviewService
{
    public Task<List<Review>> ForProductAsync(int productId) => repository.ForProductAsync(productId);

    public async Task<bool> CanAddAsync(int productId, int? userId) =>
        userId is int id && await users.GetByIdAsync(id) is { IsActive: true } &&
        await repository.CanAddAsync(productId, id);

    public async Task<Review?> FindOwnAsync(int id, int? userId) =>
        await repository.FindOwnAsync(id, (await RequireUserAsync(userId)).Id);

    public async Task AddAsync(int productId, int? userId, int rating, string? comment)
    {
        var user = await RequireUserAsync(userId);
        await repository.AddAsync(new Review
        {
            ProductId = productId,
            UserId = user.Id,
            Rating = rating,
            Comment = Validate(rating, comment)
        });
    }

    public async Task EditAsync(int id, int? userId, int rating, string? comment)
    {
        var user = await RequireUserAsync(userId);
        if (!await repository.UpdateAsync(id, user.Id, rating, Validate(rating, comment)))
            throw new KeyNotFoundException();
    }

    public async Task RemoveAsync(int id, int productId, int? userId)
    {
        var user = await RequireUserAsync(userId);
        if (!await repository.RemoveAsync(id, productId, user.Role.Name == "Admin" ? null : user.Id))
            throw new KeyNotFoundException();
    }

    private static string? Validate(int rating, string? comment)
    {
        if (rating is < 1 or > 5 || comment?.Length > 1000)
            throw new ReviewConflictException("Оценка должна быть от 1 до 5, комментарий — до 1000 символов.");

        return string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
    }

    private async Task<User> RequireUserAsync(int? userId)
    {
        if (userId is int id && await users.GetByIdAsync(id) is { IsActive: true } user)
            return user;

        throw new UnauthorizedAccessException();
    }
}
