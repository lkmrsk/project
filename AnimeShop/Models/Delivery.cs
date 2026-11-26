namespace AnimeShop.Models;

public class Delivery
{
    public int Id { get; set; }

    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public string DeliveryMethod { get; set; } = string.Empty;

    public string? TrackingNumber { get; set; }

    public string Status { get; set; } = "Pending";

    public DateTime? ShippedAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
}
