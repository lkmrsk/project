
using AnimeShop.Models;
using AnimeShop.Repositories.Interfaces;
using AnimeShop.Services.Interfaces;

namespace AnimeShop.Services;

public class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _categoryRepository;
    private readonly IUserService _userService;

    public CategoryService(
        ICategoryRepository categoryRepository,
        IUserService userService)
    {
        _categoryRepository = categoryRepository;
        _userService = userService;
    }

    private async Task EnsureAdminAsync(int userId)
    {
        var user = await _userService.GetByIdAsync(userId);

        if (user == null ||
            !user.IsActive ||
            user.Role?.Name != "Admin")
        {
            throw new UnauthorizedAccessException(
                "Только администратор может управлять категориями.");
        }
    }

    private static void ValidateCategory(
        string name,
        string? description)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException(
                "Введите название категории.");
        }

        if (name.Trim().Length > 100)
        {
            throw new ArgumentException(
                "Название не должно превышать 100 символов.");
        }

        if (description != null &&
            description.Trim().Length > 1000)
        {
            throw new ArgumentException(
                "Описание не должно превышать 1000 символов.");
        }
    }

    public async Task<List<Category>> GetAllAsync()
    {
        return await _categoryRepository.GetAllAsync();
    }

    public async Task<Category?> GetByIdAsync(int id)
    {
        if (id <= 0)
            return null;

        return await _categoryRepository.GetByIdAsync(id);
    }

    public async Task<Category> CreateAsync(
        int currentUserId,
        string name,
        string? description)
    {
        await EnsureAdminAsync(currentUserId);

        ValidateCategory(name, description);

        name = name.Trim();
        description = string.IsNullOrWhiteSpace(description)
            ? null
            : description.Trim();

        if (await _categoryRepository.NameExistsAsync(name))
        {
            throw new InvalidOperationException(
                "Категория с таким названием уже существует.");
        }

        var category = new Category
        {
            Name = name,
            Description = description
        };

        await _categoryRepository.AddAsync(category);

        return category;
    }

    public async Task UpdateAsync(
        int currentUserId,
        int id,
        string name,
        string? description)
    {
        await EnsureAdminAsync(currentUserId);

        var category = await _categoryRepository.GetByIdAsync(id);

        if (category == null)
        {
            throw new KeyNotFoundException(
                "Категория не найдена.");
        }

        ValidateCategory(name, description);

        name = name.Trim();
        description = string.IsNullOrWhiteSpace(description)
            ? null
            : description.Trim();

        if (await _categoryRepository.NameExistsAsync(name, id))
        {
            throw new InvalidOperationException(
                "Категория с таким названием уже существует.");
        }

        category.Name = name;
        category.Description = description;

        await _categoryRepository.UpdateAsync(category);
    }

    public async Task DeleteAsync(
        int currentUserId,
        int id)
    {
        await EnsureAdminAsync(currentUserId);

        var category = await _categoryRepository.GetByIdAsync(id);

        if (category == null)
        {
            throw new KeyNotFoundException(
                "Категория не найдена.");
        }

        if (await _categoryRepository.HasProductsAsync(id))
        {
            throw new InvalidOperationException(
                "Нельзя удалить категорию, в которой есть товары.");
        }

        await _categoryRepository.DeleteAsync(category);
    }
}
