using AnimeShop.Models;

namespace AnimeShop.Repositories.Interfaces;

public interface IOrderRepository
{
    Task<Order> CheckoutAsync(Order order);
    Task<List<Order>> GetAllAsync(int? userId);
    Task<Order?> GetAsync(int id, int? userId);
    Task<bool> AdvanceAsync(int id, bool payment, string? expected);
}
