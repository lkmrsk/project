using AnimeShop.Models;
using AnimeShop.Services.Interfaces;
using AnimeShop.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace AnimeShop.Controllers;

[AutoValidateAntiforgeryToken]
public class OrderController(IOrderService orders, ICartService cart, IUserService users) : Controller
{
    private int? UserId => HttpContext.Session.GetInt32("UserId");

    [HttpGet]
    public Task<IActionResult> Index() => ShowListAsync(false);

    [HttpGet]
    public Task<IActionResult> Manage() => ShowListAsync(true);

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        try
        {
            var order = await orders.GetAsync(UserId, id);
            if (order is null)
                return NotFound();

            ViewData["CanManage"] = await users.IsAdminAsync(UserId);
            return View(order);
        }
        catch (UnauthorizedAccessException)
        {
            return Login();
        }
    }

    [HttpGet]
    public Task<IActionResult> Checkout() => ShowCheckoutAsync(new CheckoutViewModel());

    [HttpPost]
    public async Task<IActionResult> Checkout(CheckoutViewModel model)
    {
        if (!ModelState.IsValid)
            return await ShowCheckoutAsync(model);

        try
        {
            var order = await orders.CheckoutAsync(UserId, new Order
            {
                ShippingCountry = model.Country.Trim(),
                ShippingCity = model.City.Trim(),
                ShippingStreet = model.Street.Trim(),
                ShippingHouse = model.House.Trim(),
                ShippingApartment = model.Apartment?.Trim(),
                ShippingPostalCode = model.PostalCode.Trim(),
                CustomerComment = model.Comment?.Trim()
            }, model.PaymentMethod, model.DeliveryMethod);

            return RedirectToAction(nameof(Details), new { id = order.Id });
        }
        catch (UnauthorizedAccessException)
        {
            return Login();
        }
        catch (OrderConflictException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return await ShowCheckoutAsync(model);
        }
    }

    [HttpPost]
    public Task<IActionResult> ConfirmDemo(int id) => AdvanceAsync(id, true, null);

    [HttpPost]
    public Task<IActionResult> AdvanceDelivery(int id, string expected) => AdvanceAsync(id, false, expected);

    private async Task<IActionResult> AdvanceAsync(int id, bool payment, string? expected)
    {
        try
        {
            await orders.AdvanceAsync(UserId, id, payment, expected);
        }
        catch (UnauthorizedAccessException)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (OrderConflictException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<IActionResult> ShowListAsync(bool management)
    {
        try
        {
            ViewData["Management"] = management;
            ViewData["CanManage"] = await users.IsAdminAsync(UserId);
            return View(nameof(Index), await orders.GetAllAsync(UserId, management));
        }
        catch (UnauthorizedAccessException)
        {
            return UserId.HasValue ? StatusCode(StatusCodes.Status403Forbidden) : Login();
        }
    }

    private async Task<IActionResult> ShowCheckoutAsync(CheckoutViewModel model)
    {
        try
        {
            var (items, total) = await cart.GetAsync(UserId);
            if (items.Count == 0 && ModelState.IsValid)
                return RedirectToAction("Index", "Cart");

            ViewData["CartTotal"] = total;
            ViewData["CanSubmit"] = items.Count > 0;
            return View(nameof(Checkout), model);
        }
        catch (UnauthorizedAccessException)
        {
            return Login();
        }
    }

    private IActionResult Login() => RedirectToAction("Login", "Account");
}
