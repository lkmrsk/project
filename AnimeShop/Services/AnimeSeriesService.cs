using AnimeShop.Models;
using AnimeShop.Repositories.Interfaces;
using AnimeShop.Services.Interfaces;

namespace AnimeShop.Services;

public class AnimeSeriesService(
    IAnimeSeriesRepository repository, IUserService userService) : IAnimeSeriesService
{
    public Task<bool> CanManageAsync(int? userId) => userService.IsAdminAsync(userId);

    public Task<List<AnimeSeries>> SearchAsync(string? title, string? sort = null)
    {
        return repository.SearchAsync(title?.Trim() ?? string.Empty, sort);
    }

    public Task<AnimeSeries?> GetByIdAsync(int id) => repository.GetByIdAsync(id);

    public async Task CreateAsync(int userId, AnimeSeries series)
    {
        await EnsureAdminAsync(userId);
        ValidateAndNormalize(series);
        series.Id = 0;
        await repository.AddAsync(series);
    }

    public async Task UpdateAsync(int userId, AnimeSeries series)
    {
        await EnsureAdminAsync(userId);
        ValidateAndNormalize(series);
        if (!await repository.UpdateAsync(series))
            throw new KeyNotFoundException("Аниме-сериал не найден.");
    }

    public async Task DeleteAsync(int userId, int id)
    {
        await EnsureAdminAsync(userId);
        if (await repository.HasProductsAsync(id))
            throw new AnimeSeriesInUseException();

        if (!await repository.DeleteAsync(id))
            throw new KeyNotFoundException("Аниме-сериал не найден.");
    }

    private async Task EnsureAdminAsync(int userId)
    {
        if (!await CanManageAsync(userId))
            throw new UnauthorizedAccessException("Управлять аниме-сериалами может только администратор.");
    }

    private static void ValidateAndNormalize(AnimeSeries series)
    {
        if (string.IsNullOrWhiteSpace(series.Title))
            throw new ArgumentException("Введите название аниме-сериала.");

        series.Title = series.Title.Trim();
        series.Description = string.IsNullOrWhiteSpace(series.Description) ? null : series.Description.Trim();
        series.Genre = string.IsNullOrWhiteSpace(series.Genre) ? null : series.Genre.Trim();

        if (series.Title.Length > AnimeSeries.TitleMaxLength)
            throw new ArgumentException($"Название должно содержать до {AnimeSeries.TitleMaxLength} символов.");

        if (series.Description?.Length > AnimeSeries.DescriptionMaxLength)
            throw new ArgumentException($"Описание должно содержать до {AnimeSeries.DescriptionMaxLength} символов.");

        if (series.Genre?.Length > AnimeSeries.GenreMaxLength)
            throw new ArgumentException($"Жанр должен содержать до {AnimeSeries.GenreMaxLength} символов.");

        series.ImageUrl = string.IsNullOrWhiteSpace(series.ImageUrl) ? null : series.ImageUrl.Trim();
        if (series.ImageUrl is string imageUrl)
        {
            if (imageUrl.Length > AnimeSeries.ImageUrlMaxLength ||
                !Uri.TryCreate(imageUrl, UriKind.Absolute, out var imageUri) ||
                imageUri.Scheme != Uri.UriSchemeHttps ||
                string.IsNullOrEmpty(imageUri.Host) ||
                !string.IsNullOrEmpty(imageUri.UserInfo))
            {
                throw new ArgumentException("Укажите полную HTTPS-ссылку на изображение.");
            }

            var host = imageUri.IdnHost.TrimEnd('.');
            if (host.Equals("pin.it", StringComparison.OrdinalIgnoreCase) ||
                System.Text.RegularExpressions.Regex.IsMatch(host,
                    @"(?:^|\.)pinterest\.(?:com|[a-z]{2}|(?:co|com)\.[a-z]{2})$",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase |
                    System.Text.RegularExpressions.RegexOptions.CultureInvariant))
            {
                throw new ArgumentException(
                    "Это ссылка на страницу Pinterest. Откройте саму картинку и скопируйте адрес изображения.");
            }
        }

        if (series.ReleaseYear is short year && (year < AnimeSeries.EarliestReleaseYear || year > DateTime.UtcNow.Year))
        {
            throw new ArgumentException(
                $"Год выпуска должен быть между {AnimeSeries.EarliestReleaseYear} и {DateTime.UtcNow.Year}.");
        }
    }
}
