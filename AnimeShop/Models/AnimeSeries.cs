namespace AnimeShop.Models;

public class AnimeSeries
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    public short? ReleaseYear { get; set; }
    public string? Genre { get; set; }

    public ICollection<ProductAnime> ProductAnimes { get; set; }
        = new List<ProductAnime>();
}
