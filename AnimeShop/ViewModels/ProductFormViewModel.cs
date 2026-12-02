using System.ComponentModel.DataAnnotations;
using AnimeShop.Models;

namespace AnimeShop.ViewModels;

public class ProductFormViewModel
{
    [Display(Name = "Название"), Required, StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Описание"), StringLength(4000)]
    public string? Description { get; set; }

    [Display(Name = "Артикул (SKU)"), Required, StringLength(100)]
    public string SKU { get; set; } = string.Empty;

    [Display(Name = "Цена"), Required]
    public string Price { get; set; } = string.Empty;

    [Display(Name = "Остаток"), Required, Range(0, int.MaxValue)]
    public int? StockQuantity { get; set; }

    [Display(Name = "Категория"), Range(1, int.MaxValue)]
    public int CategoryId { get; set; }

    [Display(Name = "Аниме-сериалы")]
    public List<int> AnimeIds { get; set; } = [];

    [Display(Name = "HTTPS-ссылка на изображение"), StringLength(2048)]
    public string? ImageUrl { get; set; }

    [Display(Name = "Опубликован")]
    public bool IsActive { get; set; } = true;

    public IReadOnlyList<Category> Categories { get; set; } = [];
    public IReadOnlyList<AnimeSeries> AnimeSeries { get; set; } = [];
}
