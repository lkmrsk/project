using System.ComponentModel.DataAnnotations;
using AnimeShop.Models;

namespace AnimeShop.ViewModels;

public class AnimeSeriesViewModel
{
    [Display(Name = "Название")]
    [Required(ErrorMessage = "Введите название аниме-сериала.")]
    [StringLength(AnimeSeries.TitleMaxLength, ErrorMessage = "Название должно содержать до {1} символов.")]
    public string Title { get; set; } = string.Empty;

    [Display(Name = "Описание")]
    [StringLength(AnimeSeries.DescriptionMaxLength, ErrorMessage = "Описание должно содержать до {1} символов.")]
    public string? Description { get; set; }

    [Display(Name = "Год выпуска")]
    public short? ReleaseYear { get; set; }

    [Display(Name = "Жанр")]
    [StringLength(AnimeSeries.GenreMaxLength, ErrorMessage = "Жанр должен содержать до {1} символов.")]
    public string? Genre { get; set; }

    [Display(Name = "Ссылка на изображение")]
    [StringLength(AnimeSeries.ImageUrlMaxLength, ErrorMessage = "Ссылка должна содержать до {1} символов.")]
    public string? ImageUrl { get; set; }
}
