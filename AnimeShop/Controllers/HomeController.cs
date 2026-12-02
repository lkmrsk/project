using AnimeShop.Models;
using AnimeShop.Services.Interfaces;
using AnimeShop.ViewModels;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace AnimeShop.Controllers
{
    public class HomeController(IProductService products, IAnimeSeriesService anime) : Controller
    {
        public async Task<IActionResult> Index()
        {
            var shelves = new List<ProductShelfViewModel>();
            foreach (var (title, sort) in new[]
            {
                ("Новинки", ProductSort.Newest),
                ("Популярные товары", ProductSort.Popular),
                ("Рекомендуемые товары", ProductSort.Recommended)
            })
            {
                var page = await products.SearchAsync(
                    new ProductQuery(null, null, null, sort, 1), null, management: false);
                shelves.Add(new ProductShelfViewModel(title, page.Items, sort));
            }

            var popularAnime = await anime.SearchAsync(null, "popular");
            var newAnime = await anime.SearchAsync(null, "new");
            foreach (var series in popularAnime.Take(12))
            {
                var page = await products.SearchAsync(
                    new ProductQuery(null, null, series.Id, ProductSort.Popular, 1), null, management: false);
                if (page.Items.Count == 0)
                    continue;

                shelves.Add(new ProductShelfViewModel($"Товары по аниме «{series.Title}»",
                    page.Items, ProductSort.Popular, AnimeId: series.Id));
                break;
            }

            return View(new HomeViewModel(shelves, popularAnime.Take(12).ToList(), newAnime.Take(12).ToList()));
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
