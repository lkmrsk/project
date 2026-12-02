namespace AnimeShop.Models;

public enum ProductSort { Newest, Name, PriceAscending, PriceDescending, Popular, Recommended }

public record ProductQuery(string? Search, int? CategoryId, int? AnimeId, ProductSort Sort, int Page, decimal? MinPrice = null, decimal? MaxPrice = null);

public record ProductPage(IReadOnlyList<Product> Items, int Page, int TotalPages, int TotalCount);

public sealed class ProductConflictException(string message, Exception? inner = null)
    : InvalidOperationException(message, inner);
