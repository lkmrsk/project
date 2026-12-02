
using AnimeShop.Models;

namespace AnimeShop.Repositories.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(int id);

    Task<User?> GetByEmailAsync(string email);

    Task<bool> EmailExistsAsync(string email);

    Task AddAsync(User user);

    Task SaveChangesAsync();

    Task<bool> HasOrdersOrProductsAsync(int userId);

    Task DeleteAsync(User user);
}
