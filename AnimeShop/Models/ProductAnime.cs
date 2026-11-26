namespace AnimeShop.Models;

public class ProductAnime
{
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public int AnimeSeriesId { get; set; }
    public AnimeSeries AnimeSeries { get; set; } = null!;
}
