
using AnimeShop.Services.Interfaces;
using AnimeShop.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace AnimeShop.Controllers;

public class AccountController : Controller
{
    private readonly IUserService _userService;

    public AccountController(IUserService userService)
    {
        _userService = userService;
    }

    // РЕГИСТРАЦИЯ

    [HttpGet]
    public IActionResult Register()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(
        RegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        try
        {
            await _userService.RegisterAsync(
                model.FirstName,
                model.LastName,
                model.Email,
                model.Password);

            TempData["Success"] =
                "Регистрация прошла успешно. Войдите в аккаунт.";

            return RedirectToAction(nameof(Login));
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError("", ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError("", ex.Message);
        }

        return View(model);
    }

    // ВХОД

    [HttpGet]
    public IActionResult Login()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(
        LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await _userService.LoginAsync(
            model.Email,
            model.Password);

        if (user == null)
        {
            ModelState.AddModelError(
                "",
                "Неверный email или пароль.");

            return View(model);
        }

        HttpContext.Session.Clear();

        HttpContext.Session.SetInt32("UserId", user.Id);
        HttpContext.Session.SetString(
            "UserName", user.FirstName);
        HttpContext.Session.SetString(
            "Role", user.Role.Name);
        HttpContext.Session.SetInt32(
            "SessionVersion", user.SessionVersion);

        return RedirectToAction("Index", "Home");
    }

    // ВЫХОД

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Logout()
    {
        HttpContext.Session.Clear();

        return RedirectToAction("Index", "Home");
    }

    // ЗАБЫЛИ ПАРОЛЬ

    [HttpGet]
    public IActionResult ForgotPassword()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(
        ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var resetUrl = Url.Action(
            nameof(ResetPassword),
            "Account",
            values: null,
            protocol: Request.Scheme);

        if (string.IsNullOrEmpty(resetUrl))
            throw new InvalidOperationException(
                "Не удалось создать ссылку восстановления.");

        await _userService.RequestPasswordResetAsync(
            model.Email,
            resetUrl);

        TempData["Success"] =
            "Если аккаунт существует, письмо отправлено.";

        return RedirectToAction(nameof(Login));
    }

    // СБРОС ПАРОЛЯ

    [HttpGet]
    public IActionResult ResetPassword(
        string email,
        string token)
    {
        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(token))
        {
            return BadRequest(
                "Некорректная ссылка восстановления.");
        }

        return View(new ResetPasswordViewModel
        {
            Email = email,
            Token = token
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(
        ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        try
        {
            bool success = await _userService.ResetPasswordAsync(
                model.Email,
                model.Token,
                model.NewPassword);

            if (!success)
            {
                ModelState.AddModelError(
                    "",
                    "Ссылка недействительна или срок её действия истёк.");

                return View(model);
            }

            HttpContext.Session.Clear();

            TempData["Success"] =
                "Пароль успешно изменён. Войдите с новым паролем.";

            return RedirectToAction(nameof(Login));
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError("", ex.Message);
            return View(model);
        }
    }
}
