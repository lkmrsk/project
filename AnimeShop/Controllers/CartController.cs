using AnimeShop.Models;
using AnimeShop.Services.Interfaces;
using AnimeShop.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace AnimeShop.Controllers;

[AutoValidateAntiforgeryToken]
public class CartController(ICartService cart) : Controller
{
    private int? CurrentUserId => HttpContext.Session.GetInt32("UserId");

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        try
        {
            var (items, total) = await cart.GetAsync(CurrentUserId);
            return View(new CartViewModel(items, total));
        }
        catch (UnauthorizedAccessException)
        {
            return Login();
        }
    }

    [HttpPost]
    public Task<IActionResult> Add(CartQuantityViewModel model) =>
        ChangeAsync(() => cart.AddAsync(CurrentUserId, model.ProductId, model.Quantity), "Товар добавлен в корзину.");

    [HttpPost]
    public Task<IActionResult> Update(CartQuantityViewModel model) =>
        ChangeAsync(() => cart.UpdateAsync(CurrentUserId, model.ProductId, model.Quantity), "Количество обновлено.");

    [HttpPost]
    public Task<IActionResult> Remove(int productId) =>
        ChangeAsync(() => cart.RemoveAsync(CurrentUserId, productId), "Позиция удалена.");

    [HttpPost]
    public Task<IActionResult> Clear() =>
        ChangeAsync(() => cart.ClearAsync(CurrentUserId), "Корзина очищена.");

    private async Task<IActionResult> ChangeAsync(Func<Task> change, string success)
    {
        if (CurrentUserId is null)
            return Login();
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Проверьте товар и количество.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            await change();
            TempData["Success"] = success;
        }
        catch (UnauthorizedAccessException)
        {
            return Login();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (CartConflictException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    private IActionResult Login() => RedirectToAction("Login", "Account");
}
