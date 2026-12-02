namespace AnimeShop.Models;

public sealed class CartConflictException(string message) : InvalidOperationException(message);
