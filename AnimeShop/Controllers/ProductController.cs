using System.Globalization;
using AnimeShop.Models;
using AnimeShop.Services.Interfaces;
using AnimeShop.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace AnimeShop.Controllers;

[AutoValidateAntiforgeryToken]
public class ProductController(
    IProductService products, ICategoryService categories, IAnimeSeriesService anime, IReviewService reviews, IUserService users) : Controller
{
    private int? CurrentUserId => HttpContext.Session.GetInt32("UserId");

    [HttpGet]
    public Task<IActionResult> Index(string? search, int? categoryId, int? animeId,
        ProductSort sort = ProductSort.Newest, int page = 1, decimal? minPrice = null, decimal? maxPrice = null) =>
        CatalogAsync(new ProductQuery(search, categoryId, animeId, sort, page, minPrice, maxPrice), false);

    [HttpGet]
    public Task<IActionResult> MyProducts(string? search, int? categoryId, int? animeId,
        ProductSort sort = ProductSort.Newest, int page = 1, decimal? minPrice = null, decimal? maxPrice = null) =>
        CatalogAsync(new ProductQuery(search, categoryId, animeId, sort, page, minPrice, maxPrice), true);

    private async Task<IActionResult> CatalogAsync(ProductQuery query, bool isManagement)
    {
        try
        {
            if (query.MinPrice is < 0 || query.MaxPrice is < 0 || query.MinPrice > query.MaxPrice)
                ModelState.AddModelError(string.Empty, "Укажите корректный диапазон цен.");

            var results = await products.SearchAsync(query, CurrentUserId, isManagement);
            var series = await anime.SearchAsync(null);
            var title = series.FirstOrDefault(item => item.Id == query.AnimeId)?.Title;
            if (query.AnimeId.HasValue && title is null)
                return NotFound();

            return View(nameof(Index), new ProductCatalogViewModel(
                query, results, await categories.GetAllAsync(), series,
                await products.CanCreateAsync(CurrentUserId), isManagement, title));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbidden();
        }
    }

    [HttpGet]
    public async Task<IActionResult> Details([FromRoute] int id)
    {
        var product = await products.GetAsync(CurrentUserId, id);
        if (product is null)
            return NotFound();

        var related = await products.SearchAsync(new ProductQuery(null, product.CategoryId, null, ProductSort.Popular, 1),
            CurrentUserId, management: false);
        ViewData["RelatedProducts"] = related.Items.Where(item => item.Id != id).Take(8).ToList();
        if (product.ProductAnimes.OrderBy(link => link.AnimeSeriesId).FirstOrDefault() is { } animeLink)
        {
            var sameAnime = await products.SearchAsync(new ProductQuery(null, null, animeLink.AnimeSeriesId, ProductSort.Popular, 1),
                CurrentUserId, management: false);
            ViewData["SameAnime"] = sameAnime.Items.Where(item => item.Id != id).Take(8).ToList();
            ViewData["RelatedAnimeId"] = animeLink.AnimeSeriesId;
        }
        ViewData["CanManage"] = await products.CanManageAsync(CurrentUserId, product);
        ViewData["Reviews"] = await reviews.ForProductAsync(id);
        ViewData["CanReview"] = await reviews.CanAddAsync(id, CurrentUserId);
        ViewData["CanModerateReviews"] = await users.IsAdminAsync(CurrentUserId);
        return View(product);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        if (!await products.CanCreateAsync(CurrentUserId))
            return Forbidden();

        return await ShowFormAsync(new ProductFormViewModel(), null);
    }

    [HttpPost]
    public Task<IActionResult> Create([Bind("Name,Description,SKU,Price,StockQuantity,CategoryId,AnimeIds,ImageUrl,IsActive")]
        ProductFormViewModel model) => SaveAsync(model, null);

    [HttpGet]
    public async Task<IActionResult> Edit([FromRoute] int id)
    {
        try
        {
            var product = await products.GetAsync(CurrentUserId, id, forManagement: true);
            if (product is null)
                return NotFound();

            return await ShowFormAsync(new ProductFormViewModel
            {
                Name = product.Name,
                Description = product.Description,
                SKU = product.SKU,
                Price = product.Price.ToString("0.00", CultureInfo.InvariantCulture),
                StockQuantity = product.StockQuantity,
                CategoryId = product.CategoryId,
                ImageUrl = product.ImageUrl,
                IsActive = product.IsActive,
                AnimeIds = product.ProductAnimes.Select(link => link.AnimeSeriesId).ToList()
            }, id);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbidden();
        }
    }

    [HttpPost]
    public Task<IActionResult> Edit([FromRoute] int id,
        [Bind("Name,Description,SKU,Price,StockQuantity,CategoryId,AnimeIds,ImageUrl,IsActive")]
        ProductFormViewModel model) => SaveAsync(model, id);

    [HttpGet]
    public async Task<IActionResult> Delete([FromRoute] int id)
    {
        try
        {
            var product = await products.GetAsync(CurrentUserId, id, forManagement: true);
            return product is null ? NotFound() : View(product);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbidden();
        }
    }

    [HttpPost, ActionName(nameof(Delete))]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int id)
    {
        try
        {
            await products.DeleteAsync(CurrentUserId, id);
            TempData["Success"] = "Товар удалён.";
            return RedirectToAction(nameof(MyProducts));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbidden();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (ProductConflictException ex)
        {
            var product = await products.GetAsync(CurrentUserId, id);
            if (product is null)
                return NotFound();

            ModelState.AddModelError(string.Empty, ex.Message);
            Response.StatusCode = StatusCodes.Status409Conflict;
            return View(nameof(Delete), product);
        }
    }

    private async Task<IActionResult> SaveAsync(ProductFormViewModel model, int? id)
    {
        try
        {
            bool validPrice = decimal.TryParse(model.Price?.Trim().Replace(',', '.'),
                NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out decimal price);
            if (!validPrice && !string.IsNullOrWhiteSpace(model.Price))
                ModelState.AddModelError(nameof(model.Price), "Укажите цену числом.");

            if (!ModelState.IsValid)
            {
                if (id is int existingId)
                {
                    if (await products.GetAsync(CurrentUserId, existingId, forManagement: true) is null)
                        return NotFound();
                }
                else if (!await products.CanCreateAsync(CurrentUserId))
                {
                    return Forbidden();
                }

                return await ShowFormAsync(model, id);
            }

            var product = new Product
            {
                Name = model.Name,
                Description = model.Description,
                SKU = model.SKU,
                Price = price,
                StockQuantity = model.StockQuantity!.Value,
                CategoryId = model.CategoryId,
                ImageUrl = model.ImageUrl,
                IsActive = model.IsActive,
                ProductAnimes = model.AnimeIds.Select(animeId => new ProductAnime { AnimeSeriesId = animeId }).ToList()
            };
            if (id is int productId)
                await products.UpdateAsync(CurrentUserId, productId, product);
            else
                await products.CreateAsync(CurrentUserId, product);

            TempData["Success"] = id.HasValue ? "Товар обновлён." : "Товар создан.";
            return RedirectToAction(nameof(Details), new { id = product.Id });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbidden();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
        }
        catch (ProductConflictException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
        }

        return await ShowFormAsync(model, id);
    }

    private async Task<IActionResult> ShowFormAsync(ProductFormViewModel model, int? id)
    {
        model.Categories = await categories.GetAllAsync();
        model.AnimeSeries = await anime.SearchAsync(null);
        ViewData["ProductId"] = id;
        return View(id.HasValue ? nameof(Edit) : nameof(Create), model);
    }

    private IActionResult Forbidden() => StatusCode(StatusCodes.Status403Forbidden);
}
