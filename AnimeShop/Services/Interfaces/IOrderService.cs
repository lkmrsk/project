using AnimeShop.Models;

namespace AnimeShop.Services.Interfaces;

public interface IOrderService
{
    Task<Order> CheckoutAsync(int? userId, Order order, string paymentMethod, string deliveryMethod);
    Task<List<Order>> GetAllAsync(int? userId, bool management);
    Task<Order?> GetAsync(int? userId, int id);
    Task AdvanceAsync(int? userId, int id, bool payment, string? expected);
}
