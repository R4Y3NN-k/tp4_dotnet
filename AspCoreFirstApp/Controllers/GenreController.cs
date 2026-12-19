using AspCoreFirstApp.Data;
using AspCoreFirstApp.Models;
using AspCoreFirstApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AspCoreFirstApp.Controllers
{
    [Authorize(Roles = IdentitySeeder.AdminRole)]
    public class GenreController : Controller
    {
        private readonly IGenreService _genres;

        public GenreController(IGenreService genres) => _genres = genres;

        [AllowAnonymous]
        public async Task<IActionResult> Index() => View(await _genres.GetAllAsync());

        public IActionResult Create() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name")] Genre genre)
        {
            if (!ModelState.IsValid)
                return View(genre);

            await _genres.CreateAsync(genre);
            TempData["Success"] = $"Genre « {genre.Name} » créé.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid id)
        {
            var error = await _genres.DeleteAsync(id);
            if (error is null)
                TempData["Success"] = "Genre supprimé.";
            else
                TempData["Error"] = error;
            return RedirectToAction(nameof(Index));
        }
    }
}
