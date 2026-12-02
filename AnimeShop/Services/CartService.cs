using AnimeShop.Models;
using AnimeShop.Repositories.Interfaces;
using AnimeShop.Services.Interfaces;

namespace AnimeShop.Services;

public class CartService(ICartRepository repository, IUserService users) : ICartService
{
    public async Task<long> GetCountAsync(int userId) =>
        await users.GetByIdAsync(userId) is { IsActive: true } ? await repository.GetCountAsync(userId) : 0;

    public async Task<(IReadOnlyList<CartItem> Items, decimal Total)> GetAsync(int? userId)
    {
        var items = await repository.GetAsync(await RequireUserAsync(userId));
        return (items, items.Sum(item => item.Product.Price * item.Quantity));
    }

    public Task AddAsync(int? userId, int productId, int quantity) =>
        SaveAsync(userId, productId, quantity, add: true);

    public Task UpdateAsync(int? userId, int productId, int quantity) =>
        SaveAsync(userId, productId, quantity, add: false);

    public async Task RemoveAsync(int? userId, int productId)
    {
        if (!await repository.RemoveAsync(await RequireUserAsync(userId), productId))
            throw new KeyNotFoundException();
    }

    public async Task ClearAsync(int? userId) => await repository.ClearAsync(await RequireUserAsync(userId));

    private async Task SaveAsync(int? userId, int productId, int quantity, bool add)
    {
        int owner = await RequireUserAsync(userId);
        if (productId <= 0 || quantity <= 0)
            throw new CartConflictException("Укажите товар и количество больше нуля.");

        await repository.SaveQuantityAsync(owner, productId, quantity, add);
    }

    private async Task<int> RequireUserAsync(int? userId)
    {
        if (userId is int id && await users.GetByIdAsync(id) is { IsActive: true })
            return id;

        throw new UnauthorizedAccessException();
    }
}
