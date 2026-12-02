using System.ComponentModel.DataAnnotations;
using AnimeShop.Models;

namespace AnimeShop.ViewModels;

public record CartViewModel(IReadOnlyList<CartItem> Items, decimal Total);

public class CartQuantityViewModel
{
    [Range(1, int.MaxValue)]
    public int ProductId { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }
}
