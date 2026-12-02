using AnimeShop.Data;
using AnimeShop.Models;
using AnimeShop.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace AnimeShop.Repositories;

public class ProductRepository(AnimeShopContext context) : IProductRepository
{
    private const int PageSize = 16;

    public async Task<ProductPage> SearchAsync(ProductQuery query, bool includeInactive, int? sellerId)
    {
        var products = context.Products.AsNoTracking();
        if (!includeInactive)
            products = products.Where(p => p.IsActive);
        if (sellerId is int owner)
            products = products.Where(p => p.SellerId == owner);
        if (query.CategoryId is int categoryId)
            products = products.Where(p => p.CategoryId == categoryId);
        if (query.AnimeId is int animeId)
            products = products.Where(p => p.ProductAnimes.Any(link => link.AnimeSeriesId == animeId));
        if (query.MinPrice is decimal minimum)
            products = products.Where(p => p.Price >= minimum);
        if (query.MaxPrice is decimal maximum)
            products = products.Where(p => p.Price <= maximum);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            string search = query.Search.Trim().Replace("!", "!!").Replace("%", "!%").Replace("_", "!_");
            string pattern = $"%{search}%";
            products = products.Where(p => EF.Functions.ILike(p.Name, pattern, "!") ||
                                           EF.Functions.ILike(p.SKU, pattern, "!"));
        }

        var sorted = query.Sort switch
        {
            ProductSort.Name => products.OrderBy(p => p.Name),
            ProductSort.PriceAscending => products.OrderBy(p => p.Price),
            ProductSort.PriceDescending => products.OrderByDescending(p => p.Price),
            ProductSort.Popular => products.OrderByDescending(p => p.OrderItems.Sum(item => (long)item.Quantity)),
            ProductSort.Recommended => products.OrderByDescending(p => p.Reviews.Average(review => (double?)review.Rating) ?? 0)
                .ThenByDescending(p => p.Reviews.Count),
            _ => products.OrderByDescending(p => p.CreatedAt)
        };
        int count = await products.CountAsync();
        int totalPages = Math.Max(1, (int)(((long)count + PageSize - 1) / PageSize));
        int page = Math.Clamp(query.Page, 1, totalPages);
        var items = await sorted.ThenBy(p => p.Id).Include(p => p.Category).Include(p => p.ProductAnimes).ThenInclude(link => link.AnimeSeries)
            .Skip((page - 1) * PageSize).Take(PageSize).ToListAsync();
        return new ProductPage(items, page, totalPages, count);
    }

    public Task<Product?> GetByIdAsync(int id) => context.Products.AsNoTracking()
        .Include(p => p.Category)
        .Include(p => p.ProductAnimes).ThenInclude(link => link.AnimeSeries)
        .SingleOrDefaultAsync(p => p.Id == id);

    public Task AddAsync(Product product) => WriteAsync(async () =>
    {
        context.Products.Add(product);
        await context.SaveChangesAsync();
        return true;
    });

    public Task<bool> UpdateAsync(Product product) => WriteAsync(async () =>
    {
        await using var transaction = await context.Database.BeginTransactionAsync();
        int rows = await context.Products.Where(p => p.Id == product.Id)
            .ExecuteUpdateAsync(update => update
                .SetProperty(p => p.Name, product.Name)
                .SetProperty(p => p.Description, product.Description)
                .SetProperty(p => p.SKU, product.SKU)
                .SetProperty(p => p.Price, product.Price)
                .SetProperty(p => p.StockQuantity, product.StockQuantity)
                .SetProperty(p => p.ImageUrl, product.ImageUrl)
                .SetProperty(p => p.CategoryId, product.CategoryId)
                .SetProperty(p => p.IsActive, product.IsActive));
        if (rows == 0)
            return false;

        var links = context.ProductAnimes.Where(link => link.ProductId == product.Id);
        var selected = product.ProductAnimes.Select(link => link.AnimeSeriesId).ToArray();
        await links.Where(link => !selected.Contains(link.AnimeSeriesId)).ExecuteDeleteAsync();
        var existing = await links.Select(link => link.AnimeSeriesId).ToListAsync();
        context.ProductAnimes.AddRange(selected.Except(existing).Select(id => new ProductAnime
        {
            ProductId = product.Id,
            AnimeSeriesId = id
        }));
        await context.SaveChangesAsync();
        await transaction.CommitAsync();
        return true;
    });

    public Task<bool> HasOrdersAsync(int id) =>
        context.OrderItems.AnyAsync(item => item.ProductId == id);

    public async Task<bool> DeleteAsync(int id)
    {
        try
        {
            return await context.Products.Where(p => p.Id == id).ExecuteDeleteAsync() == 1;
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            string message = ex.ConstraintName == "FK_OrderItems_Products_ProductId"
                ? "Товар входит в оформленный заказ. Его можно снять с публикации."
                : "Товар связан с другими записями. Его можно снять с публикации.";
            throw new ProductConflictException(message, ex);
        }
    }

    private static async Task<bool> WriteAsync(Func<Task<bool>> write)
    {
        try
        {
            return await write();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException postgres)
        {
            throw MapWriteError(postgres) ?? ex;
        }
        catch (PostgresException ex)
        {
            throw MapWriteError(ex) ?? ex;
        }
    }

    private static Exception? MapWriteError(PostgresException ex) => ex.ConstraintName switch
    {
        "IX_Products_SKU" => new ProductConflictException("Товар с таким артикулом уже существует.", ex),
        "FK_Products_Categories_CategoryId" => new ProductConflictException("Выбранная категория больше недоступна.", ex),
        "FK_ProductAnimes_AnimeSeries_AnimeSeriesId" => new ProductConflictException("Один из выбранных сериалов больше недоступен.", ex),
        _ => null
    };
}
