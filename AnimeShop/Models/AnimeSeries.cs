namespace AnimeShop.Models;

public class AnimeSeries
{
    public const int TitleMaxLength = 200;
    public const int DescriptionMaxLength = 2000;
    public const int GenreMaxLength = 100;
    public const int ImageUrlMaxLength = 2048;
    public const int EarliestReleaseYear = 1900;

    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    public short? ReleaseYear { get; set; }
    public string? Genre { get; set; }
    public string? ImageUrl { get; set; }

    public ICollection<ProductAnime> ProductAnimes { get; set; }
        = new List<ProductAnime>();
}
