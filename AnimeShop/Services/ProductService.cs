using AnimeShop.Models;
using AnimeShop.Repositories.Interfaces;
using AnimeShop.Services.Interfaces;

namespace AnimeShop.Services;

public class ProductService(
    IProductRepository products,
    ICategoryRepository categories,
    IAnimeSeriesRepository anime,
    IUserService users) : IProductService
{
    public async Task<bool> CanCreateAsync(int? userId) =>
        await GetManagerAsync(userId) is not null;

    public async Task<bool> CanManageAsync(int? userId, Product product) =>
        CanManage(await GetManagerAsync(userId), product);

    public async Task<ProductPage> SearchAsync(ProductQuery query, int? userId, bool management)
    {
        if (!management)
            return await products.SearchAsync(query, includeInactive: false, sellerId: null);

        var manager = await RequireManagerAsync(userId);
        int? sellerId = manager.Role.Name == "Admin" ? null : manager.Id;
        return await products.SearchAsync(query, includeInactive: true, sellerId);
    }

    public async Task<Product?> GetAsync(int? userId, int id, bool forManagement = false)
    {
        var manager = forManagement ? await RequireManagerAsync(userId) : null;
        var product = await products.GetByIdAsync(id);
        if (product is null)
            return null;

        if (forManagement && !CanManage(manager, product))
            throw new UnauthorizedAccessException();

        return forManagement || product.IsActive || await CanManageAsync(userId, product) ? product : null;
    }

    public async Task CreateAsync(int? userId, Product product)
    {
        var manager = await RequireManagerAsync(userId);
        product.Id = 0;
        product.SellerId = manager.Id;
        await ValidateAsync(product);
        await products.AddAsync(product);
    }

    public async Task UpdateAsync(int? userId, int id, Product product)
    {
        await RequireProductAsync(userId, id);
        product.Id = id;
        await ValidateAsync(product);
        if (!await products.UpdateAsync(product))
            throw new KeyNotFoundException();
    }

    public async Task DeleteAsync(int? userId, int id)
    {
        await RequireProductAsync(userId, id);
        if (await products.HasOrdersAsync(id))
            throw new ProductConflictException("Товар входит в оформленный заказ. Его можно снять с публикации.");

        if (!await products.DeleteAsync(id))
            throw new KeyNotFoundException();
    }

    private async Task RequireProductAsync(int? userId, int id)
    {
        if (await GetAsync(userId, id, forManagement: true) is null)
            throw new KeyNotFoundException();
    }

    private async Task<User?> GetManagerAsync(int? userId)
    {
        if (userId is not int id)
            return null;

        var user = await users.GetByIdAsync(id);
        return user is { IsActive: true, Role.Name: "Admin" or "Seller" } ? user : null;
    }

    private async Task<User> RequireManagerAsync(int? userId) =>
        await GetManagerAsync(userId) ?? throw new UnauthorizedAccessException();

    private static bool CanManage(User? manager, Product product) =>
        manager is not null && (manager.Role.Name == "Admin" || manager.Id == product.SellerId);

    private async Task ValidateAsync(Product product)
    {
        product.Name = product.Name.Trim();
        product.SKU = product.SKU.Trim();
        product.Description = string.IsNullOrWhiteSpace(product.Description) ? null : product.Description.Trim();
        product.ImageUrl = string.IsNullOrWhiteSpace(product.ImageUrl) ? null : product.ImageUrl.Trim();

        if (product.Name.Length is 0 or > 200 || product.SKU.Length is 0 or > 100)
            throw new ArgumentException("Укажите название до 200 символов и артикул до 100 символов.");
        if (product.Description?.Length > 4000)
            throw new ArgumentException("Описание должно содержать до 4000 символов.");
        if (product.Price is < 0 or > 9999999999999999.99m || decimal.Round(product.Price, 2) != product.Price)
            throw new ArgumentException("Укажите неотрицательную цену с точностью до двух знаков после запятой.");
        if (product.StockQuantity < 0)
            throw new ArgumentException("Остаток должен быть неотрицательным.");
        if (product.ImageUrl is string url &&
            (url.Length > 2048 || !Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
             uri.Scheme != Uri.UriSchemeHttps || uri.Host.Length == 0 || uri.UserInfo.Length > 0))
            throw new ArgumentException("Укажите полную HTTPS-ссылку на изображение до 2048 символов.");

        if (await categories.GetByIdAsync(product.CategoryId) is null)
            throw new ArgumentException("Выберите существующую категорию.");

        var selected = product.ProductAnimes.Select(link => link.AnimeSeriesId).Distinct().ToHashSet();
        if (selected.Count > 0)
        {
            var available = await anime.SearchAsync(string.Empty);
            if (!selected.IsSubsetOf(available.Select(series => series.Id)))
                throw new ArgumentException("Выберите существующие аниме-сериалы.");
        }

        product.ProductAnimes = selected.Select(id => new ProductAnime { AnimeSeriesId = id }).ToList();
    }
}
