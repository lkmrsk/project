using AnimeShop.Models;
using AnimeShop.Services.Interfaces;
using AnimeShop.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace AnimeShop.Controllers;

[AutoValidateAntiforgeryToken]
public class CategoryController(ICategoryService categoryService) : Controller
{
    private int? CurrentUserId => HttpContext.Session.GetInt32("UserId");

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        ViewData["CanManage"] = await categoryService.CanManageAsync(CurrentUserId);
        return View(await categoryService.GetAllAsync());
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        if (!await categoryService.CanManageAsync(CurrentUserId))
            return AccessDenied();

        return View(new CategoryViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Create(CategoryViewModel model)
    {
        return await SaveAsync(model, async userId =>
        {
            await categoryService.CreateAsync(userId, model.Name, model.Description);
        }, "Категория создана.", nameof(Create));
    }

    [HttpGet]
    public async Task<IActionResult> Edit([FromRoute] int id)
    {
        if (!await categoryService.CanManageAsync(CurrentUserId))
            return AccessDenied();

        var category = await categoryService.GetByIdAsync(id);
        if (category is null)
            return NotFound();

        return View(new CategoryViewModel
        {
            Name = category.Name,
            Description = category.Description
        });
    }

    [HttpPost]
    public Task<IActionResult> Edit([FromRoute] int id, CategoryViewModel model)
    {
        return SaveAsync(model,
            userId => categoryService.UpdateAsync(userId, id, model.Name, model.Description),
            "Категория обновлена.", nameof(Edit));
    }

    [HttpGet]
    public async Task<IActionResult> Delete([FromRoute] int id)
    {
        if (!await categoryService.CanManageAsync(CurrentUserId))
            return AccessDenied();

        var category = await categoryService.GetByIdAsync(id);
        return category is null ? NotFound() : View(category);
    }

    [HttpPost, ActionName(nameof(Delete))]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int id)
    {
        if (CurrentUserId is not int userId)
            return AccessDenied();

        try
        {
            await categoryService.DeleteAsync(userId, id);
            TempData["Success"] = "Категория удалена.";
            return RedirectToAction(nameof(Index));
        }
        catch (UnauthorizedAccessException)
        {
            return AccessDenied();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (CategoryConflictException ex)
        {
            var category = await categoryService.GetByIdAsync(id);
            if (category is null)
                return NotFound();

            ModelState.AddModelError(string.Empty, ex.Message);
            Response.StatusCode = StatusCodes.Status409Conflict;
            return View(nameof(Delete), category);
        }
    }

    private IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View("AccessDenied", CurrentUserId.HasValue);
    }

    private async Task<IActionResult> SaveAsync(
        CategoryViewModel model, Func<int, Task> save, string successMessage, string viewName)
    {
        if (CurrentUserId is not int userId)
            return AccessDenied();

        if (!ModelState.IsValid)
        {
            if (!await categoryService.CanManageAsync(userId))
                return AccessDenied();

            return View(viewName, model);
        }

        try
        {
            await save(userId);
            TempData["Success"] = successMessage;
            return RedirectToAction(nameof(Index));
        }
        catch (UnauthorizedAccessException)
        {
            return AccessDenied();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
        }
        catch (CategoryConflictException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
        }

        return View(viewName, model);
    }
}
