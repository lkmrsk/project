using Microsoft.EntityFrameworkCore;
using AnimeShop.Data;
using AnimeShop.Data.Development;
using AnimeShop.Models;
using AnimeShop.Services;
using AnimeShop.Services.Interfaces;
using AnimeShop.Repositories;
using AnimeShop.Repositories.Interfaces;
using Microsoft.AspNetCore.Identity;

const string seedCommand = "--seed-dev-accounts";
const string catalogCommand = "--seed-dev-catalog";
bool seedDevelopmentAccounts = args.Contains(seedCommand, StringComparer.Ordinal);
bool seedDevelopmentCatalog = args.Contains(catalogCommand, StringComparer.Ordinal);
var builder = WebApplication.CreateBuilder(args.Where(arg => arg is not (seedCommand or catalogCommand)).ToArray());

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<AnimeShopContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));


builder.Services.AddScoped<
    IUserRepository, UserRepository>();

builder.Services.AddScoped<
    IUserService, UserService>();

builder.Services.AddScoped<
    IPasswordHasher<User>, PasswordHasher<User>>();

builder.Services.AddScoped<
    IEmailSender, SmtpEmailSender>();

builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<ICategoryService, CategoryService>();

builder.Services.AddScoped<IAnimeSeriesRepository, AnimeSeriesRepository>();
builder.Services.AddScoped<IAnimeSeriesService, AnimeSeriesService>();

builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IProductService, ProductService>();

builder.Services.AddScoped<ICartRepository, CartRepository>();
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<IFavoriteRepository, FavoriteRepository>();
builder.Services.AddScoped<IFavoriteService, FavoriteService>();

builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IReviewRepository, ReviewRepository>();
builder.Services.AddScoped<IReviewService, ReviewService>();

builder.Services.AddScoped<DemoCatalogRepository>();

builder.Services.AddDataProtection();

builder.Services.AddDistributedMemoryCache();

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy =
        CookieSecurePolicy.Always;
});


var app = builder.Build();

if (seedDevelopmentAccounts || seedDevelopmentCatalog)
{
    await using var seedApp = app;
    if (!seedApp.Environment.IsDevelopment())
        throw new InvalidOperationException("Демонстрационные данные доступны только в окружении Development.");

    if (seedDevelopmentAccounts)
        await DevelopmentAccountSeeder.RunAsync(seedApp.Services, seedApp.Configuration);
    if (seedDevelopmentCatalog)
        await DevelopmentCatalogSeeder.RunAsync(seedApp.Services, seedApp.Configuration);
    return;
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseSession();

app.Use(async (context, next) =>
{
    var session = context.Session;

    int? userId = session.GetInt32("UserId");

    if (userId.HasValue)
    {
        var userService = context.RequestServices
            .GetRequiredService<IUserService>();

        var user = await userService
            .GetByIdAsync(userId.Value);

        int? sessionVersion =
            session.GetInt32("SessionVersion");

        if (user == null ||
            !user.IsActive ||
            sessionVersion != user.SessionVersion)
        {
            session.Clear();
        }
        else
        {
            session.SetString("Role", user.Role.Name);
            session.SetString("UserName", user.FirstName);
        }
    }

    await next();
});


app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
