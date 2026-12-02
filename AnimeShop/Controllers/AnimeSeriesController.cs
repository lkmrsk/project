using AnimeShop.Models;
using AnimeShop.Services.Interfaces;
using AnimeShop.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace AnimeShop.Controllers;

[AutoValidateAntiforgeryToken]
public class AnimeSeriesController(IAnimeSeriesService service, IProductService products) : Controller
{
    private int? CurrentUserId => HttpContext.Session.GetInt32("UserId");

    [HttpGet]
    public async Task<IActionResult> Index(string? title, string? sort)
    {
        ViewData["CanManage"] = await service.CanManageAsync(CurrentUserId);
        ViewData["TitleFilter"] = title;
        ViewData["Sort"] = sort;
        return View(await service.SearchAsync(title, sort));
    }

    [HttpGet]
    public async Task<IActionResult> Details([FromRoute] int id)
    {
        var series = await service.GetByIdAsync(id);
        if (series is null)
            return NotFound();

        var related = await products.SearchAsync(new ProductQuery(null, null, id, ProductSort.Popular, 1),
            CurrentUserId, management: false);
        ViewData["Products"] = related.Items;
        return View(series);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        if (!await service.CanManageAsync(CurrentUserId))
            return StatusCode(StatusCodes.Status403Forbidden);

        return View(new AnimeSeriesViewModel());
    }

    [HttpPost]
    public Task<IActionResult> Create(AnimeSeriesViewModel model)
    {
        return SaveAsync(null, model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit([FromRoute] int id)
    {
        if (!await service.CanManageAsync(CurrentUserId))
            return StatusCode(StatusCodes.Status403Forbidden);

        var series = await service.GetByIdAsync(id);
        if (series is null)
            return NotFound();

        return View(new AnimeSeriesViewModel
        {
            Title = series.Title,
            Description = series.Description,
            ReleaseYear = series.ReleaseYear,
            Genre = series.Genre,
            ImageUrl = series.ImageUrl
        });
    }

    [HttpPost]
    public Task<IActionResult> Edit([FromRoute] int id, AnimeSeriesViewModel model)
    {
        return SaveAsync(id, model);
    }

    [HttpGet]
    public async Task<IActionResult> Delete([FromRoute] int id)
    {
        if (!await service.CanManageAsync(CurrentUserId))
            return StatusCode(StatusCodes.Status403Forbidden);

        var series = await service.GetByIdAsync(id);
        return series is null ? NotFound() : View(series);
    }

    [HttpPost, ActionName(nameof(Delete))]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int id)
    {
        if (CurrentUserId is not int userId)
            return StatusCode(StatusCodes.Status403Forbidden);

        try
        {
            await service.DeleteAsync(userId, id);
            TempData["Success"] = "Аниме-сериал удалён.";
            return RedirectToAction(nameof(Index));
        }
        catch (UnauthorizedAccessException)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (AnimeSeriesInUseException ex)
        {
            var series = await service.GetByIdAsync(id);
            if (series is null)
                return NotFound();

            ModelState.AddModelError(string.Empty, ex.Message);
            Response.StatusCode = StatusCodes.Status409Conflict;
            return View(nameof(Delete), series);
        }
    }

    private async Task<IActionResult> SaveAsync(int? id, AnimeSeriesViewModel model)
    {
        if (CurrentUserId is not int userId)
            return StatusCode(StatusCodes.Status403Forbidden);

        var viewName = id.HasValue ? nameof(Edit) : nameof(Create);
        if (!ModelState.IsValid)
        {
            if (!await service.CanManageAsync(userId))
                return StatusCode(StatusCodes.Status403Forbidden);

            return View(viewName, model);
        }

        var series = new AnimeSeries
        {
            Id = id.GetValueOrDefault(),
            Title = model.Title,
            Description = model.Description,
            ReleaseYear = model.ReleaseYear,
            Genre = model.Genre,
            ImageUrl = model.ImageUrl
        };

        try
        {
            if (id.HasValue)
                await service.UpdateAsync(userId, series);
            else
                await service.CreateAsync(userId, series);

            TempData["Success"] = id.HasValue ? "Аниме-сериал обновлён." : "Аниме-сериал добавлен.";
            return RedirectToAction(nameof(Index));
        }
        catch (UnauthorizedAccessException)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(viewName, model);
        }
    }
}
