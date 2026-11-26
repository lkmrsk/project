namespace AnimeShop.Models;

public class Product
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public string SKU { get; set; } = string.Empty;

    public decimal Price { get; set; }
    public int StockQuantity { get; set; }

    public string? ImageUrl { get; set; }

    // Категория товара
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    // Продавец — владелец товара
    public int SellerId { get; set; }
    public User Seller { get; set; } = null!;

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ProductAnime> ProductAnimes { get; set; }
        = new List<ProductAnime>();

    public ICollection<CartItem> CartItems { get; set; }
        = new List<CartItem>();

    public ICollection<OrderItem> OrderItems { get; set; }
        = new List<OrderItem>();

    public ICollection<Review> Reviews { get; set; }
        = new List<Review>();

    public ICollection<Favorite> Favorites { get; set; }
        = new List<Favorite>();
}
