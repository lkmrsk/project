
using System.ComponentModel.DataAnnotations;

namespace AnimeShop.ViewModels;

public class ProfileViewModel
{
    public int Id { get; set; }

    public string FirstName { get; set; } = "";

    public string LastName { get; set; } = "";

    public string Email { get; set; } = "";

    public string? Phone { get; set; }

    public string Role { get; set; } = "";

    public DateTime CreatedAt { get; set; }
}

public class EditProfileViewModel
{
    [Required(ErrorMessage = "Введите имя")]
    [StringLength(50, MinimumLength = 2)]
    public string FirstName { get; set; } = "";

    [Required(ErrorMessage = "Введите фамилию")]
    [StringLength(50, MinimumLength = 2)]
    public string LastName { get; set; } = "";

    [Required(ErrorMessage = "Введите email")]
    [EmailAddress(ErrorMessage = "Некорректный email")]
    public string Email { get; set; } = "";

    [Phone(ErrorMessage = "Некорректный номер телефона")]
    public string? Phone { get; set; }
}

public class DeleteAccountViewModel
{
    [Required(ErrorMessage = "Введите пароль")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";
}
