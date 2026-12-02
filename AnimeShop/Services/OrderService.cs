using AnimeShop.Models;
using AnimeShop.Repositories.Interfaces;
using AnimeShop.Services.Interfaces;

namespace AnimeShop.Services;

public class OrderService(IOrderRepository repository, IUserService users) : IOrderService
{
    public async Task<Order> CheckoutAsync(int? userId, Order order, string paymentMethod, string deliveryMethod)
    {
        var user = await RequireUserAsync(userId);
        if (paymentMethod != OrderOptions.Demo || deliveryMethod is not (OrderOptions.Courier or OrderOptions.Pickup))
            throw new OrderConflictException("Выберите доступные способы оплаты и доставки.");

        if (new[] { order.ShippingCountry, order.ShippingCity, order.ShippingStreet, order.ShippingHouse,
                    order.ShippingPostalCode }.Any(value => string.IsNullOrWhiteSpace(value) || value.Length > 100) ||
            order.ShippingApartment?.Length > 100 || order.CustomerComment?.Length > 1000)
            throw new OrderConflictException("Проверьте поля адреса и комментарий к заказу.");

        order.UserId = user.Id;
        order.Payments.Add(new Payment { PaymentMethod = paymentMethod });
        order.Delivery = new Delivery { DeliveryMethod = deliveryMethod };
        return await repository.CheckoutAsync(order);
    }

    public async Task<List<Order>> GetAllAsync(int? userId, bool management)
    {
        var user = await RequireUserAsync(userId);
        if (management && user.Role.Name != "Admin")
            throw new UnauthorizedAccessException();

        return await repository.GetAllAsync(management ? null : user.Id);
    }

    public async Task<Order?> GetAsync(int? userId, int id)
    {
        var user = await RequireUserAsync(userId);
        return await repository.GetAsync(id, user.Role.Name == "Admin" ? null : user.Id);
    }

    public async Task AdvanceAsync(int? userId, int id, bool payment, string? expected)
    {
        var user = await RequireUserAsync(userId);
        if (user.Role.Name != "Admin")
            throw new UnauthorizedAccessException();

        if (!await repository.AdvanceAsync(id, payment, expected))
            throw new KeyNotFoundException();
    }

    private async Task<User> RequireUserAsync(int? userId)
    {
        if (userId is int id && await users.GetByIdAsync(id) is { IsActive: true } user)
            return user;

        throw new UnauthorizedAccessException();
    }
}
