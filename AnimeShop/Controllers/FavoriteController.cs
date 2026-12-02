using AnimeShop.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace AnimeShop.Controllers;

[AutoValidateAntiforgeryToken]
public class FavoriteController(IFavoriteService favorites) : Controller
{
    private int? CurrentUserId => HttpContext.Session.GetInt32("UserId");

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        try
        {
            return View(await favorites.GetAsync(CurrentUserId));
        }
        catch (UnauthorizedAccessException)
        {
            return Login();
        }
    }

    [HttpPost]
    public async Task<IActionResult> Add(int productId)
    {
        try
        {
            if (!await favorites.AddAsync(CurrentUserId, productId))
                return NotFound();

            TempData["Success"] = "Товар в избранном.";
            return RedirectToAction(nameof(Index));
        }
        catch (UnauthorizedAccessException)
        {
            return Login();
        }
    }

    [HttpPost]
    public async Task<IActionResult> Remove(int productId)
    {
        try
        {
            if (!await favorites.RemoveAsync(CurrentUserId, productId))
                return NotFound();

            TempData["Success"] = "Товар удалён из избранного.";
            return RedirectToAction(nameof(Index));
        }
        catch (UnauthorizedAccessException)
        {
            return Login();
        }
    }

    private IActionResult Login() => RedirectToAction("Login", "Account");
}
