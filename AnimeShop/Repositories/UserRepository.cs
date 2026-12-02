using AnimeShop.Data;
using AnimeShop.Models;
using AnimeShop.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AnimeShop.Repositories;

public class UserRepository : IUserRepository
{
    private readonly AnimeShopContext _context;

    public UserRepository(AnimeShopContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByIdAsync(int id)
    {
        return await _context.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Id == id);
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        return await _context.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Email == email);
    }

    public async Task<bool> EmailExistsAsync(string email)
    {
        return await _context.Users
            .AnyAsync(u => u.Email == email);
    }

    public async Task AddAsync(User user)
    {
        await _context.Users.AddAsync(user);
        await _context.SaveChangesAsync();
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();

    }


    public async Task<bool> HasOrdersOrProductsAsync(int userId)
    {
        bool hasOrders = await _context.Orders
            .AnyAsync(o => o.UserId == userId);

        bool hasProducts = await _context.Products
            .AnyAsync(p => p.SellerId == userId);

        return hasOrders || hasProducts;
    }

    public async Task DeleteAsync(User user)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        // Удаляем позиции корзины пользователя
        await _context.CartItems
            .Where(c => c.UserId == user.Id)
            .ExecuteDeleteAsync();

        // Удаляем избранные товары
        await _context.Favorites
            .Where(f => f.UserId == user.Id)
            .ExecuteDeleteAsync();

        // Удаляем отзывы пользователя
        await _context.Reviews
            .Where(r => r.UserId == user.Id)
            .ExecuteDeleteAsync();

        // Удаляем сам аккаунт
        _context.Users.Remove(user);

        await _context.SaveChangesAsync();

        await transaction.CommitAsync();
    }

}
