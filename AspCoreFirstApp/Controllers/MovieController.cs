using AspCoreFirstApp.Data;
using AspCoreFirstApp.Models;
using AspCoreFirstApp.Services;
using AspCoreFirstApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MongoDB.Driver;

namespace AspCoreFirstApp.Controllers
{
    // Controller -> Service -> Repository -> DbContext : aucun DbContext ici.
    [Route("[controller]")]
    [Authorize(Roles = IdentitySeeder.AdminRole)]
    public class MovieController : Controller
    {
        private readonly IMovieService _movies;
        private readonly IGenreService _genres;
        private readonly IReviewService _reviews;

        public MovieController(IMovieService movies, IGenreService genres, IReviewService reviews)
        {
            _movies = movies;
            _genres = genres;
            _reviews = reviews;
        }

        // GET /Movie?genreId=...&onlyAvailable=true&sortOrder=name&page=1
        [AllowAnonymous]
        [HttpGet("")]
        [HttpGet("Index")]
        public async Task<IActionResult> Index(string? sortOrder, Guid? genreId, bool onlyAvailable = false, int page = 1, int pageSize = 5)
        {
            sortOrder ??= "name";
            ViewData["CurrentSort"] = sortOrder;
            ViewData["IdSort"] = sortOrder == "id" ? "id_desc" : "id";
            ViewData["NameSort"] = sortOrder == "name" ? "name_desc" : "name";
            ViewData["GenreSort"] = sortOrder == "genre" ? "genre_desc" : "genre";
            ViewData["GenreId"] = genreId;
            ViewData["OnlyAvailable"] = onlyAvailable;
            ViewBag.Genres = new SelectList(await _genres.GetAllAsync(), nameof(Genre.Id), nameof(Genre.Name), genreId);

            return View(await _movies.GetMoviesPagedAsync(new MovieQuery(genreId, onlyAvailable, sortOrder, page, pageSize)));
        }

        [AllowAnonymous]
        [HttpGet("Details/{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            var movie = await _movies.GetDetailsAsync(id);
            if (movie is null)
                return NotFound();

            return View(await BuildDetailsAsync(movie, new ReviewInput { MovieId = id, Author = User.Identity?.Name ?? "" }));
        }

        [Authorize]
        [HttpPost("AddReview/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddReview(int id, [Bind(Prefix = nameof(MovieDetailsViewModel.NewReview))] ReviewInput input)
        {
            var movie = await _movies.GetDetailsAsync(id);
            if (movie is null)
                return NotFound();

            input.MovieId = id;
            if (!ModelState.IsValid)
                return View(nameof(Details), await BuildDetailsAsync(movie, input));

            try
            {
                await _reviews.AddAsync(id, input);
                TempData["Success"] = "Merci pour votre avis !";
            }
            catch (Exception ex) when (ex is TimeoutException or MongoException)
            {
                TempData["Error"] = MongoUnavailableMessage(ex);
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpGet("Create")]
        public async Task<IActionResult> Create()
        {
            await PopulateGenresAsync();
            return View();
        }

        [HttpPost("Create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
        {
            await ValidateGenreAsync(movie.GenreId);
            if (!ModelState.IsValid)
            {
                await PopulateGenresAsync(movie.GenreId);
                return View(movie);
            }

            await _movies.CreateAsync(movie);
            return RedirectToAction(nameof(Index));
        }

        [HttpGet("Edit/{id:int}")]
        public async Task<IActionResult> Edit(int id)
        {
            var movie = await _movies.GetDetailsAsync(id);
            if (movie is null)
                return NotFound();

            await PopulateGenresAsync(movie.GenreId);
            return View(movie);
        }

        [HttpPost("Edit/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Name,GenreId")] Movie input)
        {
            input.Id = id;
            await ValidateGenreAsync(input.GenreId);
            if (!ModelState.IsValid)
            {
                await PopulateGenresAsync(input.GenreId);
                return View(input);
            }

            if (!await _movies.UpdateAsync(id, input.Name, input.GenreId))
                return NotFound();

            return RedirectToAction(nameof(Index));
        }

        [HttpGet("Delete/{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var movie = await _movies.GetDetailsAsync(id);
            return movie is null ? NotFound() : View(movie);
        }

        [HttpPost("Delete/{id:int}")]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var error = await _movies.DeleteAsync(id);
            if (error is not null)
            {
                TempData["Error"] = error;
                return RedirectToAction(nameof(Delete), new { id });
            }

            return RedirectToAction(nameof(Index));
        }

        [AllowAnonymous]
        [HttpGet("released/{year:int:length(4)}/{month:int:range(1,12)?}")]
        public IActionResult ByRelease(int year, int? month) =>
            month.HasValue
                ? Content($"Films sortis en {month:D2}/{year}")
                : Content($"Films sortis en {year} (tous les mois)");

        private async Task<MovieDetailsViewModel> BuildDetailsAsync(Movie movie, ReviewInput input)
        {
            var model = new MovieDetailsViewModel { Movie = movie, NewReview = input };
            try
            {
                var reviews = await _reviews.GetForMovieAsync(movie.Id);
                model.Reviews = reviews.Reviews;
                model.AverageRating = reviews.Average;
                model.ReviewCount = reviews.Count;
            }
            catch (Exception ex) when (ex is TimeoutException or MongoException)
            {
                model.MongoError = MongoUnavailableMessage(ex);
            }
            return model;
        }

        private async Task PopulateGenresAsync(object? selectedGenreId = null) =>
            ViewBag.Genres = new SelectList(await _genres.GetAllAsync(), nameof(Genre.Id), nameof(Genre.Name), selectedGenreId);

        private async Task ValidateGenreAsync(Guid genreId)
        {
            if (genreId == Guid.Empty)
            {
                if (ModelState.GetFieldValidationState(nameof(Movie.GenreId)) != Microsoft.AspNetCore.Mvc.ModelBinding.ModelValidationState.Invalid)
                    ModelState.AddModelError(nameof(Movie.GenreId), "Veuillez choisir un genre.");
            }
            else if (!await _genres.ExistsAsync(genreId))
            {
                ModelState.AddModelError(nameof(Movie.GenreId), "Ce genre n'existe pas.");
            }
        }

        private static string MongoUnavailableMessage(Exception ex) =>
            $"MongoDB est injoignable (serveur démarré sur mongodb://localhost:27017 ?). Détail : {ex.GetType().Name}.";
    }
}
