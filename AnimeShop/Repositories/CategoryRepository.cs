
using AnimeShop.Data;
using AnimeShop.Models;
using AnimeShop.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using Npgsql;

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
        string pattern = name.Replace("!", "!!").Replace("%", "!%").Replace("_", "!_");

        return await _context.Categories
            .AnyAsync(c =>
                EF.Functions.ILike(c.Name, pattern, "!") &&
                (!excludeId.HasValue || c.Id != excludeId.Value));
    }

    public async Task<bool> HasProductsAsync(int categoryId)
    {
        return await _context.Products
            .AnyAsync(p => p.CategoryId == categoryId);
    }

    public Task AddAsync(Category category)
    {
        return SaveAsync(category, isNew: true);
    }

    public Task UpdateAsync(Category category)
    {
        return SaveAsync(category, isNew: false);
    }

    private async Task SaveAsync(Category category, bool isNew)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();

        // Сериализуем запись категорий перед проверкой имени без учёта регистра.
        await _context.Database.ExecuteSqlRawAsync(
            """LOCK TABLE "Categories" IN SHARE ROW EXCLUSIVE MODE""");

        if (await NameExistsAsync(category.Name, isNew ? null : category.Id))
        {
            throw new CategoryConflictException(
                "Категория с таким названием уже существует.");
        }

        if (isNew)
        {
            _context.Categories.Add(category);
        }
        else
        {
            var entry = _context.Entry(category);
            entry.Property(c => c.Name).IsModified = true;
            entry.Property(c => c.Description).IsModified = true;
        }

        try
        {
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new KeyNotFoundException("Категория не найдена.", ex);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "IX_Categories_Name" })
        {
            throw new CategoryConflictException(
                "Категория с таким названием уже существует.", ex);
        }
    }

    public async Task DeleteAsync(Category category)
    {
        _context.Categories.Remove(category);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new KeyNotFoundException("Категория не найдена.", ex);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.ForeignKeyViolation,
              ConstraintName: "FK_Products_Categories_CategoryId" })
        {
            throw new CategoryConflictException(
                "Нельзя удалить категорию, в которой есть товары.", ex);
        }
    }
}
