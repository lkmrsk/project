namespace AnimeShop.Models;

public sealed class AnimeSeriesInUseException(Exception? innerException = null)
    : InvalidOperationException("Нельзя удалить аниме-сериал, связанный с товарами.", innerException);
