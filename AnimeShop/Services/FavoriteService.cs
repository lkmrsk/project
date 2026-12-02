using AnimeShop.Models;
using AnimeShop.Repositories.Interfaces;
using AnimeShop.Services.Interfaces;

namespace AnimeShop.Services;

public class FavoriteService(IFavoriteRepository repository, IUserService users) : IFavoriteService
{
    public async Task<List<Favorite>> GetAsync(int? userId) =>
        await repository.GetAsync(await RequireUserAsync(userId));

    public async Task<bool> AddAsync(int? userId, int productId) =>
        await repository.AddAsync(await RequireUserAsync(userId), productId);

    public async Task<bool> RemoveAsync(int? userId, int productId) =>
        await repository.RemoveAsync(await RequireUserAsync(userId), productId);

    private async Task<int> RequireUserAsync(int? userId)
    {
        if (userId is int id && await users.GetByIdAsync(id) is { IsActive: true })
            return id;

        throw new UnauthorizedAccessException();
    }
}
