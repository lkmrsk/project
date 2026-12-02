using AnimeShop.Data;
using AnimeShop.Models;
using Microsoft.EntityFrameworkCore;

namespace AnimeShop.Repositories;

internal sealed class DemoCatalogRepository(AnimeShopContext context)
{
    public async Task<DemoCatalogResult> SeedAsync(DemoCatalogData data, string? sellerEmail)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();
        await context.Database.ExecuteSqlRawAsync("""
            LOCK TABLE "Categories", "Products", "AnimeSeries" IN SHARE ROW EXCLUSIVE MODE
            """);

        var sellers = context.Users.Where(user => user.IsActive && user.Role.Name == "Seller");
        if (!string.IsNullOrWhiteSpace(sellerEmail))
        {
            string normalizedEmail = sellerEmail.Trim().ToLowerInvariant();
            sellers = sellers.Where(user => user.Email == normalizedEmail);
        }

        var matchingSellers = await sellers.AsNoTracking().OrderBy(user => user.Id).Take(2).ToListAsync();
        var seller = matchingSellers.Count == 1 ? matchingSellers[0] : null;
        var categoryMap = new Dictionary<string, Category>(StringComparer.Ordinal);
        var existingCategories = await context.Categories.OrderBy(category => category.Id).ToListAsync();
        var existingSeries = await context.AnimeSeries.OrderBy(series => series.Id).ToListAsync();
        int categoryCount = 0;
        int animeCount = 0;
        int productCount = 0;

        foreach (var entry in data.Categories)
        {
            var category = existingCategories.FirstOrDefault(item => SameName(item.Name, entry.Name)) ??
                existingCategories.FirstOrDefault(item => entry.Aliases.Any(alias => SameName(item.Name, alias)));
            if (category is null)
            {
                category = new Category { Name = entry.Name };
                context.Categories.Add(category);
                existingCategories.Add(category);
                categoryCount++;
            }

            categoryMap.Add(entry.Code, category);
        }

        var seriesMap = new Dictionary<string, AnimeSeries>(StringComparer.Ordinal);
        foreach (var entry in data.Anime)
        {
            var series = existingSeries.FirstOrDefault(item => item.ReleaseYear == entry.Year && SameName(item.Title, entry.Title))
                ?? existingSeries.FirstOrDefault(item => item.ReleaseYear is null && SameName(item.Title, entry.Title));
            if (series is null)
            {
                series = new AnimeSeries
                {
                    Title = entry.Title,
                    ReleaseYear = entry.Year,
                    Genre = entry.Genre,
                    Description = entry.Description
                };
                context.AnimeSeries.Add(series);
                animeCount++;
            }

            seriesMap.Add(entry.Title, series);
        }

        await context.SaveChangesAsync();

        if (seller is not null)
        {
            var existingSkus = (await context.Products.Select(product => product.SKU).ToListAsync())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var seriesIds = seriesMap.Values.Select(series => series.Id).ToArray();
            var existingLinks = (await context.ProductAnimes.Where(link => seriesIds.Contains(link.AnimeSeriesId))
                .Select(link => new { link.AnimeSeriesId, link.Product.Name }).ToListAsync())
                .ToLookup(link => link.AnimeSeriesId);

            foreach (var entry in data.Anime)
            {
                int seriesId = seriesMap[entry.Title].Id;
                foreach (var item in entry.Products)
                {
                    if (!existingSkus.Add(item.Sku) || existingLinks[seriesId].Any(link => SameName(link.Name, item.Name)))
                        continue;

                    context.Products.Add(new Product
                    {
                        Name = item.Name,
                        SKU = item.Sku,
                        Description = item.Description,
                        Price = item.Price,
                        StockQuantity = item.Stock,
                        SellerId = seller.Id,
                        CategoryId = categoryMap[item.Category].Id,
                        ProductAnimes = [new ProductAnime { AnimeSeriesId = seriesId }]
                    });
                    productCount++;
                }
            }

            await context.SaveChangesAsync();
        }

        await transaction.CommitAsync();
        return new DemoCatalogResult(categoryCount, animeCount, productCount, seller?.Email);
    }

    private static bool SameName(string left, string right) =>
        string.Equals(Normalize(left), Normalize(right), StringComparison.OrdinalIgnoreCase);

    private static string Normalize(string value) => value.Trim().Replace('ё', 'е').Replace('Ё', 'Е')
        .Replace(" x ", " × ", StringComparison.OrdinalIgnoreCase)
        .Replace(" х ", " × ", StringComparison.OrdinalIgnoreCase);
}
