
using AnimeShop.Data;
using AnimeShop.Models;
using AnimeShop.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AnimeShop.Repositories;

public class CategoryRepository : ICategoryRepository
{
    private readonly AnimeShopContext _context;

    public CategoryRepository(AnimeShopContext context)
    {
        _context = context;
    }

    public async Task<List<Category>> GetAllAsync()
    {
        return await _context.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ToListAsync();
    }

    public async Task<Category?> GetByIdAsync(int id)
    {
        return await _context.Categories
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<bool> NameExistsAsync(
        string name,
        int? excludeId = null)
    {
        string normalizedName = name.Trim().ToLower();

        return await _context.Categories
            .AnyAsync(c =>
                c.Name.ToLower() == normalizedName &&
                (!excludeId.HasValue ||
                 c.Id != excludeId.Value));
    }

    public async Task<bool> HasProductsAsync(int categoryId)
    {
        return await _context.Products
            .AnyAsync(p => p.CategoryId == categoryId);
    }

    public async Task AddAsync(Category category)
    {
        await _context.Categories.AddAsync(category);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Category category)
    {
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Category category)
    {
        _context.Categories.Remove(category);
        await _context.SaveChangesAsync();
    }
}
