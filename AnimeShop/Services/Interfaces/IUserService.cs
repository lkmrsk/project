using AnimeShop.Models;

namespace AnimeShop.Services.Interfaces;

public interface IUserService
{
    Task<User> RegisterAsync(
        string firstName,
        string lastName,
        string email,
        string password);

    Task<User?> LoginAsync(
        string email,
        string password);

    Task<User?> GetByIdAsync(int id);

    Task<bool> IsAdminAsync(int? userId);

    Task RequestPasswordResetAsync(
        string email,
        string resetPageUrl);

    Task<bool> ResetPasswordAsync(
        string email,
        string token,
        string newPassword);

    Task<User> UpdateProfileAsync(
        int userId,
        string firstName,
        string lastName,
        string email,
        string? phone);

    Task DeleteAccountAsync(
        int userId,
        string password);

}
