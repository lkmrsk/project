using AnimeShop.Data;
using AnimeShop.Models;
using AnimeShop.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace AnimeShop.Repositories;

public class OrderRepository(AnimeShopContext context) : IOrderRepository
{
    public async Task<Order> CheckoutAsync(Order order)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();
        var users = await context.Database.SqlQuery<int>($"""
            SELECT "Id" AS "Value" FROM "Users"
            WHERE "Id" = {order.UserId} AND "IsActive" FOR UPDATE
            """).ToListAsync();
        if (users.Count == 0)
            throw new UnauthorizedAccessException();

        var cart = await context.CartItems.Where(item => item.UserId == order.UserId).ToListAsync();
        if (cart.Count == 0)
            throw new OrderConflictException("Корзина пуста.");

        var products = await context.Products.FromSqlInterpolated($"""
            SELECT p.* FROM "Products" p
            JOIN "CartItems" c ON c."ProductId" = p."Id"
            WHERE c."UserId" = {order.UserId}
            ORDER BY p."Id" FOR UPDATE OF p
            """).ToDictionaryAsync(product => product.Id);

        foreach (var item in cart)
        {
            var product = products[item.ProductId];
            if (!product.IsActive || item.Quantity <= 0 || product.StockQuantity < item.Quantity)
                throw new OrderConflictException($"Проверьте доступное количество товара «{product.Name}».");

            product.StockQuantity -= item.Quantity;
            order.OrderItems.Add(new OrderItem
            {
                ProductId = product.Id,
                Quantity = item.Quantity,
                UnitPrice = product.Price
            });
        }

        const decimal maximumTotal = 9999999999999999.99m;
        foreach (var item in order.OrderItems)
        {
            if (item.Subtotal > maximumTotal - order.TotalAmount)
                throw new OrderConflictException("Сумма заказа превышает допустимый предел.");
            order.TotalAmount += item.Subtotal;
        }

        order.Payments.Single().Amount = order.TotalAmount;
        context.Orders.Add(order);
        context.CartItems.RemoveRange(cart);
        await context.SaveChangesAsync();
        await transaction.CommitAsync();
        return order;
    }

    public Task<List<Order>> GetAllAsync(int? userId) => VisibleOrders(userId)
        .Include(order => order.OrderItems).ThenInclude(item => item.Product)
        .OrderByDescending(order => order.OrderDate).ThenByDescending(order => order.Id)
        .ToListAsync();

    public Task<Order?> GetAsync(int id, int? userId) => VisibleOrders(userId)
        .Include(order => order.OrderItems).ThenInclude(item => item.Product)
        .Include(order => order.Payments).Include(order => order.Delivery).AsSplitQuery()
        .SingleOrDefaultAsync(order => order.Id == id);

    public async Task<bool> AdvanceAsync(int id, bool payment, string? expected)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();
        var locked = await context.Orders.FromSqlInterpolated(
            $"""SELECT * FROM "Orders" WHERE "Id" = {id} FOR UPDATE""").ToListAsync();
        var order = locked.SingleOrDefault();
        if (order is null)
            return false;

        if (payment)
        {
            var demo = await context.Payments.FirstOrDefaultAsync(item =>
                item.OrderId == id && item.PaymentMethod == OrderOptions.Demo && item.Status == OrderOptions.Pending);
            if (demo is null)
                throw new OrderConflictException("Демонстрационная оплата уже обработана или отсутствует.");

            demo.Status = OrderOptions.DemoConfirmed;
        }
        else
        {
            var delivery = await context.Deliveries.SingleOrDefaultAsync(item => item.OrderId == id);
            if (expected == OrderOptions.Pending && delivery?.Status == expected)
            {
                bool confirmed = await context.Payments.AnyAsync(item => item.OrderId == id &&
                    item.PaymentMethod == OrderOptions.Demo && item.Status == OrderOptions.DemoConfirmed);
                if (!confirmed)
                    throw new OrderConflictException("Сначала подтвердите демонстрационную оплату.");

                delivery.Status = OrderOptions.InTransit;
                delivery.ShippedAt = DateTime.UtcNow;
                order.Status = OrderOptions.InTransit;
            }
            else if (expected == OrderOptions.InTransit && delivery?.Status == expected)
            {
                delivery.Status = OrderOptions.Delivered;
                delivery.DeliveredAt = DateTime.UtcNow;
                order.Status = OrderOptions.Delivered;
            }
            else
            {
                throw new OrderConflictException("Для этой доставки больше нет доступных переходов.");
            }
        }

        await context.SaveChangesAsync();
        await transaction.CommitAsync();
        return true;
    }

    private IQueryable<Order> VisibleOrders(int? userId) => context.Orders.AsNoTracking()
        .Where(order => !userId.HasValue || order.UserId == userId.Value);
}
