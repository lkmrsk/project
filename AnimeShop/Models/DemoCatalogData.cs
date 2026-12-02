namespace AnimeShop.Models;

internal sealed record DemoCatalogData(DemoCategory[] Categories, DemoAnime[] Anime);
internal sealed record DemoCategory(string Code, string Name, string[] Aliases);
internal sealed record DemoAnime(string Title, short Year, string Genre, string Description, DemoProduct[] Products);
internal sealed record DemoProduct(string Sku, string Category, string Name, decimal Price, int Stock, string Description);
internal sealed record DemoCatalogResult(int CategoriesAdded, int AnimeAdded, int ProductsAdded, string? SellerEmail);
