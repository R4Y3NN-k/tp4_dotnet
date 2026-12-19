using AspCoreFirstApp.Data;
using AspCoreFirstApp.Models;
using AspCoreFirstApp.Services;
using AspCoreFirstApp.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Controllers
{
    public class RentalController : Controller
    {
        private readonly ApplicationDbContext _catalog;
        private readonly RentalDbContext _rentals;
        private readonly RentalService _rentalService;

        public RentalController(ApplicationDbContext catalog, RentalDbContext rentals, RentalService rentalService)
        {
            _catalog = catalog;
            _rentals = rentals;
            _rentalService = rentalService;
        }

        // GET /Rental
        public async Task<IActionResult> Index()
        {
            var rentals = await _rentals.Rentals
                .AsNoTracking()
                .Include(r => r.Customer)
                .OrderByDescending(r => r.RentedAt)
                .ToListAsync();

            // Movie est dans une autre base : pas d'Include possible, « jointure » en mémoire.
            var movieIds = rentals.Select(r => r.MovieId).Distinct().ToList();
            var movieNames = await _catalog.Movies
                .AsNoTracking()
                .Where(m => movieIds.Contains(m.Id))
                .ToDictionaryAsync(m => m.Id, m => m.Name);

            var rows = rentals
                .Select(r => new RentalRow(
                    r.Id,
                    r.MovieId,
                    movieNames.GetValueOrDefault(r.MovieId, $"(film #{r.MovieId} introuvable)"),
                    r.Customer?.Name ?? "?",
                    r.RentedAt))
                .ToList();

            return View(rows);
        }

        // GET /Rental/Create
        public async Task<IActionResult> Create()
        {
            await PopulateListsAsync();
            return View(new RentalCreateViewModel());
        }

        // POST /Rental/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(RentalCreateViewModel input)
        {
            if (ModelState.IsValid)
            {
                var result = await _rentalService.RentAsync(input.MovieId, input.CustomerId);
                if (result.Success)
                    return RedirectToAction(nameof(Index));

                ModelState.AddModelError(string.Empty, result.Error!);
            }

            await PopulateListsAsync();
            return View(input);
        }

        // POST /Rental/Return/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Return(int id)
        {
            var result = await _rentalService.ReturnAsync(id);
            if (!result.Success)
                TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateListsAsync()
        {
            var movies = await _catalog.Movies.AsNoTracking()
                .Where(m => m.IsAvailable)
                .OrderBy(m => m.Name)
                .ToListAsync();
            var customers = await _rentals.Customers.AsNoTracking()
                .OrderBy(c => c.Name)
                .ToListAsync();

            ViewBag.Movies = new SelectList(movies, nameof(Movie.Id), nameof(Movie.Name));
            ViewBag.Customers = new SelectList(customers, nameof(Customer.Id), nameof(Customer.Name));
        }
    }
}
