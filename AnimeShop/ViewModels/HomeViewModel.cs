using AnimeShop.Models;

namespace AnimeShop.ViewModels;

public record ProductShelfViewModel(string Title, IReadOnlyList<Product> Items, ProductSort Sort = ProductSort.Newest,
    int? CategoryId = null, int? AnimeId = null);

public record HomeViewModel(
    IReadOnlyList<ProductShelfViewModel> ProductShelves,
    IReadOnlyList<AnimeSeries> PopularAnime,
    IReadOnlyList<AnimeSeries> NewAnime);
