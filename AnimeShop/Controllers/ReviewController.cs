using AnimeShop.Models;
using AnimeShop.Services.Interfaces;
using AnimeShop.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace AnimeShop.Controllers;

[AutoValidateAntiforgeryToken]
public class ReviewController(IReviewService reviews) : Controller
{
    private int? UserId => HttpContext.Session.GetInt32("UserId");

    [HttpGet]
    public async Task<IActionResult> Create([FromRoute] int id)
    {
        if (UserId is null)
            return Login();
        if (!await reviews.CanAddAsync(id, UserId))
            return StatusCode(StatusCodes.Status403Forbidden);

        return Form(id, null, new ReviewViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromRoute] int id, ReviewViewModel model)
    {
        if (UserId is null)
            return Login();
        if (!ModelState.IsValid)
            return await reviews.CanAddAsync(id, UserId)
                ? Form(id, null, model) : StatusCode(StatusCodes.Status403Forbidden);

        try
        {
            await reviews.AddAsync(id, UserId, model.Rating, model.Comment);
            return ReturnToProduct(id);
        }
        catch (UnauthorizedAccessException)
        {
            return Login();
        }
        catch (ReviewConflictException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return Form(id, null, model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit([FromRoute] int id)
    {
        try
        {
            var review = await reviews.FindOwnAsync(id, UserId);
            return review is null ? NotFound() : Form(review.ProductId, id,
                new ReviewViewModel { Rating = review.Rating, Comment = review.Comment });
        }
        catch (UnauthorizedAccessException)
        {
            return Login();
        }
    }

    [HttpPost]
    public async Task<IActionResult> Edit([FromRoute] int id, ReviewViewModel model)
    {
        try
        {
            var review = await reviews.FindOwnAsync(id, UserId);
            if (review is null)
                return NotFound();

            if (!ModelState.IsValid)
                return Form(review.ProductId, id, model);

            await reviews.EditAsync(id, UserId, model.Rating, model.Comment);
            return ReturnToProduct(review.ProductId);
        }
        catch (UnauthorizedAccessException)
        {
            return Login();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpPost]
    public async Task<IActionResult> Delete([FromRoute] int id, int productId)
    {
        try
        {
            await reviews.RemoveAsync(id, productId, UserId);
            return ReturnToProduct(productId);
        }
        catch (UnauthorizedAccessException)
        {
            return Login();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    private ViewResult Form(int productId, int? reviewId, ReviewViewModel model)
    {
        ViewData["ProductId"] = productId;
        ViewData["ReviewId"] = reviewId;
        return View("Form", model);
    }

    private IActionResult Login() => RedirectToAction("Login", "Account");
    private IActionResult ReturnToProduct(int id) => RedirectToAction("Details", "Product", new { id });
}
