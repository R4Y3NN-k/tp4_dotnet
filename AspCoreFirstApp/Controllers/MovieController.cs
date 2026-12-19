using AspCoreFirstApp.Data;
using AspCoreFirstApp.Models;
using AspCoreFirstApp.Services;
using AspCoreFirstApp.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;

namespace AspCoreFirstApp.Controllers
{
    [Route("[controller]")]
    public class MovieController : Controller
    {
        private const int DefaultPageSize = 5;
        private static readonly string[] SortKeys =
            { "id", "id_desc", "name", "name_desc", "genre", "genre_desc" };

        private readonly ApplicationDbContext _db;
        private readonly RentalDbContext _rentalDb;
        private readonly RentalService _rentalService;
        private readonly ReviewService _reviews;

        public MovieController(ApplicationDbContext db, RentalDbContext rentalDb, RentalService rentalService, ReviewService reviews)
        {
            _db = db;
            _rentalDb = rentalDb;
            _rentalService = rentalService;
            _reviews = reviews;
        }

        // GET /Movie?sortOrder=genre_desc&page=2&pageSize=5
        [HttpGet("")]
        [HttpGet("Index")]
        public async Task<IActionResult> Index(string? sortOrder, int page = 1, int pageSize = DefaultPageSize)
        {
            sortOrder = SortKeys.Contains(sortOrder) ? sortOrder : "name";
            pageSize = Math.Clamp(pageSize, 1, 50);

            ViewData["CurrentSort"] = sortOrder;
            ViewData["IdSort"] = sortOrder == "id" ? "id_desc" : "id";
            ViewData["NameSort"] = sortOrder == "name" ? "name_desc" : "name";
            ViewData["GenreSort"] = sortOrder == "genre" ? "genre_desc" : "genre";

            // Include : on affiche le NOM du genre (et non son Guid).
            IQueryable<Movie> query = _db.Movies.AsNoTracking().Include(m => m.Genre);

            query = sortOrder switch
            {
                "id" => query.OrderBy(m => m.Id),
                "id_desc" => query.OrderByDescending(m => m.Id),
                "name_desc" => query.OrderByDescending(m => m.Name).ThenBy(m => m.Id),
                "genre" => query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Name).ThenBy(m => m.Id),
                "genre_desc" => query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Name).ThenBy(m => m.Id),
                _ => query.OrderBy(m => m.Name).ThenBy(m => m.Id),
            };

            return View(await PaginatedList<Movie>.CreateAsync(query, page, pageSize));
        }

        // GET /Movie/Details/1 : film (SQL Server) + avis et moyenne (MongoDB)
        [HttpGet("Details/{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            var movie = await FindMovieAsync(id);
            if (movie is null)
                return NotFound();

            return View(await BuildDetailsAsync(movie, new ReviewInput { MovieId = id }));
        }

        // POST /Movie/Rent/1 : location via RentalService (deux bases)
        [HttpPost("Rent/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Rent(int id, int customerId)
        {
            if (customerId <= 0)
            {
                TempData["Error"] = "Veuillez choisir un client.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var result = await _rentalService.RentAsync(id, customerId);
            if (result.Success)
                TempData["Success"] = "Film loué avec succès.";
            else
                TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Details), new { id });
        }

        // POST /Movie/AddReview/1 : insertion d'un avis dans MongoDB
        [HttpPost("AddReview/{id:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddReview(int id, [Bind(Prefix = nameof(MovieDetailsViewModel.NewReview))] ReviewInput input)
        {
            var movie = await FindMovieAsync(id);
            if (movie is null)
                return NotFound();

            input.MovieId = id;
            if (!ModelState.IsValid)
                return View(nameof(Details), await BuildDetailsAsync(movie, input));

            var review = new MovieReview
            {
                MovieId = id,
                Author = input.Author.Trim(),
                Rating = input.Rating,
                Comment = string.IsNullOrWhiteSpace(input.Comment) ? null : input.Comment.Trim(),
                Tags = (input.Tags ?? string.Empty)
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList(),
                CreatedAt = DateTime.UtcNow
            };

            try
            {
                await _reviews.CreateAsync(review);
                TempData["Success"] = "Merci pour votre avis !";
            }
            catch (Exception ex) when (ex is TimeoutException or MongoException)
            {
                TempData["Error"] = MongoUnavailableMessage(ex);
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        // GET /Movie/Create
        [HttpGet("Create")]
        public async Task<IActionResult> Create()
        {
            await PopulateGenresAsync();
            return View();
        }

        // POST /Movie/Create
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

            movie.IsAvailable = true;   // non saisi par l'utilisateur
            _db.Movies.Add(movie);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // GET /Movie/Edit/1
        [HttpGet("Edit/{id:int}")]
        public async Task<IActionResult> Edit(int id)
        {
            var movie = await _db.Movies.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
            if (movie is null)
                return NotFound();

            await PopulateGenresAsync(movie.GenreId);
            return View(movie);
        }

        // POST /Movie/Edit/1 : TryUpdateModelAsync ne copie que Name et GenreId.
        [HttpPost("Edit/{id:int}")]
        [ActionName("Edit")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditPost(int id)
        {
            var movieToUpdate = await _db.Movies.FirstOrDefaultAsync(m => m.Id == id);
            if (movieToUpdate is null)
                return NotFound();

            if (await TryUpdateModelAsync(movieToUpdate, "", m => m.Name, m => m.GenreId))
            {
                await ValidateGenreAsync(movieToUpdate.GenreId);
                if (ModelState.IsValid)
                {
                    try
                    {
                        await _db.SaveChangesAsync();
                        return RedirectToAction(nameof(Index));
                    }
                    catch (DbUpdateConcurrencyException)
                    {
                        if (!await _db.Movies.AnyAsync(m => m.Id == id))
                            return NotFound();
                        throw;
                    }
                }
            }

            await PopulateGenresAsync(movieToUpdate.GenreId);
            return View(movieToUpdate);
        }

        // GET /Movie/Delete/1
        [HttpGet("Delete/{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var movie = await FindMovieAsync(id);
            return movie is null ? NotFound() : View(movie);
        }

        // POST /Movie/Delete/1
        [HttpPost("Delete/{id:int}")]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var movie = await _db.Movies.FindAsync(id);
            if (movie is not null)
            {
                // Rental.MovieId est une référence logique (autre base) : aucune FK ne protège le film.
                if (!movie.IsAvailable)
                {
                    TempData["Error"] = "Ce film est actuellement loué : enregistrez son retour avant de le supprimer.";
                    return RedirectToAction(nameof(Delete), new { id });
                }

                _db.Movies.Remove(movie);
                await _db.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        // TP1 : GET /Movie/released/2020/03
        [HttpGet("released/{year:int:length(4)}/{month:int:range(1,12)?}")]
        public IActionResult ByRelease(int year, int? month)
        {
            return month.HasValue
                ? Content($"Films sortis en {month:D2}/{year}")
                : Content($"Films sortis en {year} (tous les mois)");
        }

        private Task<Movie?> FindMovieAsync(int id) =>
            _db.Movies.AsNoTracking().Include(m => m.Genre).FirstOrDefaultAsync(m => m.Id == id);

        private async Task<MovieDetailsViewModel> BuildDetailsAsync(Movie movie, ReviewInput input)
        {
            var model = new MovieDetailsViewModel
            {
                Movie = movie,
                NewReview = input,
                Customers = await _rentalDb.Customers
                    .AsNoTracking()
                    .OrderBy(c => c.Name)
                    .Select(c => new SelectListItem { Text = c.Name, Value = c.Id.ToString() })
                    .ToListAsync()
            };

            try
            {
                model.Reviews = await _reviews.GetByMovieAsync(movie.Id);
                var stats = await _reviews.GetRatingStatsAsync(movie.Id);
                model.AverageRating = stats.Average;
                model.ReviewCount = stats.Count;
            }
            catch (Exception ex) when (ex is TimeoutException or MongoException)
            {
                // Le catalogue (SQL Server) reste utilisable même si MongoDB est arrêté.
                model.MongoError = MongoUnavailableMessage(ex);
            }

            return model;
        }

        private async Task PopulateGenresAsync(object? selectedGenreId = null)
        {
            var genres = await _db.Genres.AsNoTracking().OrderBy(g => g.Name).ToListAsync();
            ViewBag.Genres = new SelectList(genres, nameof(Genre.Id), nameof(Genre.Name), selectedGenreId);
        }

        private async Task ValidateGenreAsync(Guid genreId)
        {
            if (genreId == Guid.Empty)
            {
                if (!ModelState.ContainsKey(nameof(Movie.GenreId)) || ModelState[nameof(Movie.GenreId)]!.Errors.Count == 0)
                    ModelState.AddModelError(nameof(Movie.GenreId), "Veuillez choisir un genre.");
            }
            else if (!await _db.Genres.AnyAsync(g => g.Id == genreId))
            {
                ModelState.AddModelError(nameof(Movie.GenreId), "Ce genre n'existe pas.");
            }
        }

        private static string MongoUnavailableMessage(Exception ex) =>
            "MongoDB est injoignable (le serveur est-il démarré sur mongodb://localhost:27017 ?). "
            + $"Détail : {ex.GetType().Name}.";
    }
}
