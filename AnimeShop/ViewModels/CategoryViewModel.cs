using System.ComponentModel.DataAnnotations;

namespace AnimeShop.ViewModels;

public class CategoryViewModel
{
    [Display(Name = "Название")]
    [Required(ErrorMessage = "Введите название категории.")]
    [StringLength(100, ErrorMessage = "Название не должно превышать 100 символов.")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Описание")]
    [StringLength(1000, ErrorMessage = "Описание не должно превышать 1000 символов.")]
    public string? Description { get; set; }
}
