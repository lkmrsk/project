using System.Text.RegularExpressions;
using AnimeShop.Models;
using AnimeShop.Repositories.Interfaces;
using AnimeShop.Services.Interfaces;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;

namespace AnimeShop.Services;

public class UserService : IUserService
{
    private const int CustomerRoleId = 3;

    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly IEmailSender _emailSender;
    private readonly ITimeLimitedDataProtector _tokenProtector;

    public UserService(
        IUserRepository userRepository,
        IPasswordHasher<User> passwordHasher,
        IEmailSender emailSender,
        IDataProtectionProvider dataProtectionProvider)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _emailSender = emailSender;

        _tokenProtector = dataProtectionProvider
            .CreateProtector("AnimeShop.PasswordReset.v1")
            .ToTimeLimitedDataProtector();
    }

    internal static void ValidatePassword(string password)
    {
        if (string.IsNullOrEmpty(password) ||
            !Regex.IsMatch(
                password,
                @"^(?=.*[A-Za-z])(?=.*\d).{8,64}$"))
        {
            throw new ArgumentException(
                "Пароль должен содержать от 8 до 64 " +
                "символов, хотя бы одну латинскую " +
                "букву и одну цифру.");
        }
    }

    public async Task<User> RegisterAsync(
        string firstName,
        string lastName,
        string email,
        string password)
    {
        if (string.IsNullOrWhiteSpace(firstName) ||
            string.IsNullOrWhiteSpace(lastName) ||
            string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException(
                "Заполните все обязательные поля.");
        }

        firstName = firstName.Trim();
        lastName = lastName.Trim();
        email = email.Trim().ToLowerInvariant();

        const string namePattern =
            @"^[\p{L}][\p{L}\s'-]{1,49}$";

        if (!Regex.IsMatch(firstName, namePattern) ||
            !Regex.IsMatch(lastName, namePattern))
        {
            throw new ArgumentException(
                "Имя и фамилия должны содержать " +
                "от 2 до 50 допустимых символов.");
        }

        const string emailPattern =
            @"^[^\s@]+@[^\s@]+\.[^\s@]+$";

        if (email.Length > 255 ||
            !Regex.IsMatch(email, emailPattern))
        {
            throw new ArgumentException(
                "Некорректный email.");
        }

        ValidatePassword(password);

        if (await _userRepository.EmailExistsAsync(email))
        {
            throw new InvalidOperationException(
                "Пользователь с таким email уже существует.");
        }

        var user = new User
        {
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            RoleId = CustomerRoleId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        user.PasswordHash =
            _passwordHasher.HashPassword(user, password);

        await _userRepository.AddAsync(user);

        return user;
    }

    public async Task<User?> LoginAsync(
        string email,
        string password)
    {
        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrEmpty(password))
        {
            return null;
        }

        email = email.Trim().ToLowerInvariant();

        var user = await _userRepository.GetByEmailAsync(email);

        if (user == null || !user.IsActive)
        {
            return null;
        }

        var result = _passwordHasher.VerifyHashedPassword(
            user,
            user.PasswordHash,
            password);

        if (result == PasswordVerificationResult.Failed)
        {
            return null;
        }

        return user;
    }

    public async Task<User?> GetByIdAsync(int id)
    {
        if (id <= 0)
            return null;

        return await _userRepository.GetByIdAsync(id);
    }

    public async Task<bool> IsAdminAsync(int? userId)
    {
        if (userId is not int id)
            return false;

        var user = await GetByIdAsync(id);
        return user is { IsActive: true, Role.Name: "Admin" };
    }

    public async Task RequestPasswordResetAsync(
        string email,
        string resetPageUrl)
    {
        if (string.IsNullOrWhiteSpace(email))
            return;

        email = email.Trim().ToLowerInvariant();

        var user = await _userRepository.GetByEmailAsync(email);

        // Не раскрываем существование аккаунта
        if (user == null || !user.IsActive)
            return;

        // Токен привязан к текущему хешу пароля
        var payload = $"{user.Id}|{user.PasswordHash}";

        var token = _tokenProtector.Protect(
            payload,
            TimeSpan.FromMinutes(30));

        var separator = resetPageUrl.Contains('?')
            ? "&"
            : "?";

        var resetLink = resetPageUrl + separator +
            "email=" + Uri.EscapeDataString(user.Email) +
            "&token=" + Uri.EscapeDataString(token);

        await _emailSender.SendPasswordResetEmailAsync(
            user.Email,
            resetLink);
    }

    public async Task<bool> ResetPasswordAsync(
        string email,
        string token,
        string newPassword)
    {
        ValidatePassword(newPassword);

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        email = email.Trim().ToLowerInvariant();

        var user = await _userRepository.GetByEmailAsync(email);

        if (user == null || !user.IsActive)
            return false;

        string payload;

        try
        {
            // Проверка подписи и срока действия
            payload = _tokenProtector.Unprotect(token);
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            return false;
        }

        var expectedPayload =
            $"{user.Id}|{user.PasswordHash}";

        if (payload != expectedPayload)
        {
            return false;
        }

        // Устанавливаем новый хеш
        user.PasswordHash =
            _passwordHasher.HashPassword(user, newPassword);

        // Отзываем ранее созданные сессии
        user.SessionVersion++;

        await _userRepository.SaveChangesAsync();

        return true;
    }


    public async Task<User> UpdateProfileAsync(
        int userId,
        string firstName,
        string lastName,
        string email,
        string? phone)
    {
        var user = await _userRepository.GetByIdAsync(userId);

        if (user == null || !user.IsActive)
        {
            throw new InvalidOperationException(
                "Пользователь не найден.");
        }

        if (string.IsNullOrWhiteSpace(firstName) ||
            string.IsNullOrWhiteSpace(lastName) ||
            string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException(
                "Заполните обязательные поля.");
        }

        firstName = firstName.Trim();
        lastName = lastName.Trim();
        email = email.Trim().ToLowerInvariant();

        phone = string.IsNullOrWhiteSpace(phone)
            ? null
            : phone.Trim();

        const string namePattern =
            @"^[\p{L}][\p{L}\s'-]{1,49}$";

        if (!Regex.IsMatch(firstName, namePattern) ||
            !Regex.IsMatch(lastName, namePattern))
        {
            throw new ArgumentException(
                "Имя и фамилия должны содержать от 2 до 50 символов.");
        }

        const string emailPattern =
            @"^[^\s@]+@[^\s@]+\.[^\s@]+$";

        if (email.Length > 255 ||
            !Regex.IsMatch(email, emailPattern))
        {
            throw new ArgumentException(
                "Некорректный email.");
        }

        if (phone != null &&
            !Regex.IsMatch(phone, @"^\+?[0-9()\s-]{7,20}$"))
        {
            throw new ArgumentException(
                "Некорректный номер телефона.");
        }

        if (user.Email != email)
        {
            bool emailExists =
                await _userRepository.EmailExistsAsync(email);

            if (emailExists)
            {
                throw new InvalidOperationException(
                    "Этот email уже используется.");
            }
        }

        user.FirstName = firstName;
        user.LastName = lastName;
        user.Email = email;
        user.Phone = phone;

        await _userRepository.SaveChangesAsync();

        return user;
    }

    public async Task DeleteAccountAsync(
        int userId,
        string password)
    {
        var user = await _userRepository.GetByIdAsync(userId);

        if (user == null || !user.IsActive)
        {
            throw new InvalidOperationException(
                "Аккаунт не найден.");
        }

        if (string.IsNullOrEmpty(password))
        {
            throw new ArgumentException(
                "Введите пароль для подтверждения.");
        }

        var passwordResult =
            _passwordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash,
                password);

        if (passwordResult == PasswordVerificationResult.Failed)
        {
            throw new ArgumentException(
                "Неверный пароль.");
        }

        bool hasDependencies =
            await _userRepository.HasOrdersOrProductsAsync(userId);

        if (hasDependencies)
        {
            throw new InvalidOperationException(
                "Нельзя удалить аккаунт, пока с ним связаны " +
                "заказы или товары продавца.");
        }

        await _userRepository.DeleteAsync(user);
    }



}
