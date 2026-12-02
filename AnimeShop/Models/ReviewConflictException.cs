namespace AnimeShop.Models;

public sealed class ReviewConflictException(string message) : InvalidOperationException(message);
