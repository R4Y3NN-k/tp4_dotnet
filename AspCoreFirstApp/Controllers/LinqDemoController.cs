using AspCoreFirstApp.Data;
using AspCoreFirstApp.Services;
using AspCoreFirstApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AspCoreFirstApp.Controllers
{
    // Page de démonstration des requêtes LINQ 1 à 12 (I.4 et I.5) et du SQL généré.
    [Authorize(Roles = IdentitySeeder.AdminRole)]
    public class LinqDemoController : Controller
    {
        private readonly IMovieService _movies;
        private readonly IGenreService _genres;
        private readonly IRentalService _rentals;

        public LinqDemoController(IMovieService movies, IGenreService genres, IRentalService rentals)
        {
            _movies = movies;
            _genres = genres;
            _rentals = rentals;
        }

        public async Task<IActionResult> Index(Guid? genreId, string? keyword, bool onlyAvailable = false, int customerId = 1, int page = 1)
        {
            var genres = await _genres.GetAllAsync();
            var genre = genreId ?? genres.FirstOrDefault(g => g.Name == "Science-fiction")?.Id ?? genres.FirstOrDefault()?.Id ?? Guid.Empty;
            var query = new MovieQuery(genre, true, "name", page, 2);

            var model = new LinqDemoViewModel
            {
                GenreId = genre,
                Keyword = keyword,
                OnlyAvailable = onlyAvailable,
                CustomerId = customerId,
                Genres = genres,
                ByGenreChoice = await _movies.GetByGenreChoiceAsync(genre),
                SortedByNameThenGenre = await _movies.GetAllSortedByNameThenGenreAsync(),
                ByGenreId = await _movies.GetByGenreIdAsync(genre),
                AvailablePage = await _movies.GetMoviesPagedAsync(query),
                AvailablePageSql = _movies.GetMoviesPagedSql(query),
                EarlyToList = await _movies.GetAvailableByGenreEarlyToListAsync(genre, page, 2),
                MovieList = await _movies.GetMovieListAsync(),
                CountByGenre = await _movies.GetMovieCountByGenreAsync(),
                SearchResults = await _movies.SearchAsync(keyword, genreId, onlyAvailable),
                LastRentals = await _rentals.GetLastRentalsAsync(customerId, 3),
                MostRented = await _rentals.GetMostRentedMoviesAsync(5),
                NeverRented = await _rentals.GetNeverRentedMoviesAsync(),
                AverageRentalsPerCustomer = await _rentals.GetAverageRentalsPerCustomerAsync()
            };

            foreach (var g in genres)
                model.CanDeleteGenre[g.Name] = await _genres.CanDeleteGenreAsync(g.Id);

            return View(model);
        }
    }
}
