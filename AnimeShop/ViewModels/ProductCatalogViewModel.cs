using AnimeShop.Models;

namespace AnimeShop.ViewModels;

public record ProductCatalogViewModel(
    ProductQuery Query, ProductPage Results,
    IReadOnlyList<Category> Categories, IReadOnlyList<AnimeSeries> AnimeSeries,
    bool CanCreate, bool IsManagement, string? AnimeTitle);
