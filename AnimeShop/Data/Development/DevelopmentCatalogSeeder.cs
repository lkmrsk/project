using System.Text.Json;
using AnimeShop.Models;
using AnimeShop.Repositories;

namespace AnimeShop.Data.Development;

internal static class DevelopmentCatalogSeeder
{
    public static async Task RunAsync(IServiceProvider services, IConfiguration configuration)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Data", "Development", "catalog.json");
        await using var input = File.OpenRead(path);
        var data = await JsonSerializer.DeserializeAsync<DemoCatalogData>(input, new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? throw new InvalidOperationException("Файл демонстрационного каталога пуст.");

        await using var scope = services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<DemoCatalogRepository>();
        var result = await repository.SeedAsync(data, configuration["DevelopmentCatalog:SellerEmail"]);

        Console.WriteLine($"Добавлено: категорий {result.CategoriesAdded}, аниме {result.AnimeAdded}, товаров {result.ProductsAdded}.");
        if (result.SellerEmail is null)
            Console.WriteLine("Товары пропущены. Укажите email существующего активного Seller через DevelopmentCatalog:SellerEmail либо оставьте одного активного Seller.");
        else
            Console.WriteLine($"Владелец новых товаров: {result.SellerEmail}.");
    }
}
