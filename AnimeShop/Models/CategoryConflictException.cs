namespace AnimeShop.Models;

public sealed class CategoryConflictException(string message, Exception? innerException = null)
    : InvalidOperationException(message, innerException);
