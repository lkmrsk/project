using System.ComponentModel.DataAnnotations;

namespace AnimeShop.ViewModels;

public class ReviewViewModel
{
    [Display(Name = "Оценка"), Range(1, 5, ErrorMessage = "Выберите оценку от 1 до 5.")]
    public int Rating { get; set; }

    [Display(Name = "Комментарий"), StringLength(1000, ErrorMessage = "Допустимо до 1000 символов.")]
    public string? Comment { get; set; }
}
