using AnimeShop.Models;
using AnimeShop.Repositories.Interfaces;
using AnimeShop.Services;
using Microsoft.AspNetCore.Identity;

namespace AnimeShop.Data.Development;

internal static class DevelopmentAccountSeeder
{
    public static async Task RunAsync(IServiceProvider services, IConfiguration configuration)
    {
        var adminPassword = configuration["DevelopmentAccounts:AdminPassword"];
        var sellerPassword = configuration["DevelopmentAccounts:SellerPassword"];

        if (string.IsNullOrEmpty(adminPassword) || string.IsNullOrEmpty(sellerPassword))
        {
            throw new InvalidOperationException(
                "Задайте DevelopmentAccounts:AdminPassword и DevelopmentAccounts:SellerPassword в User Secrets.");
        }

        UserService.ValidatePassword(adminPassword);
        UserService.ValidatePassword(sellerPassword);

        await using var scope = services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

        await EnsureAccountAsync("Admin", "admin@animeshop.test", 1, adminPassword, repository, hasher);
        await EnsureAccountAsync("Seller", "seller@animeshop.test", 2, sellerPassword, repository, hasher);
    }

    private static async Task EnsureAccountAsync(
        string name, string email, int roleId, string password,
        IUserRepository repository, IPasswordHasher<User> hasher)
    {
        var existing = await repository.GetByEmailAsync(email);
        if (existing is not null)
        {
            if (!existing.IsActive || existing.RoleId != roleId)
                throw new InvalidOperationException($"Адрес {email} уже занят другой учётной записью.");

            Console.WriteLine($"Учётная запись уже существует: {email}");
            return;
        }

        var user = new User
        {
            FirstName = name,
            LastName = "Test",
            Email = email,
            RoleId = roleId
        };
        user.PasswordHash = hasher.HashPassword(user, password);

        await repository.AddAsync(user);
        Console.WriteLine($"Создана учётная запись: {email}");
    }
}
