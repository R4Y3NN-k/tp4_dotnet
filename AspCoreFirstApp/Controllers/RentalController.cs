using AspCoreFirstApp.Data;
using AspCoreFirstApp.Models;
using AspCoreFirstApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AspCoreFirstApp.Controllers
{
    [Authorize]   // louer, Mes locations : utilisateur authentifié
    public class RentalController : Controller
    {
        private readonly IRentalService _rentals;
        private readonly UserManager<ApplicationUser> _userManager;

        public RentalController(IRentalService rentals, UserManager<ApplicationUser> userManager)
        {
            _rentals = rentals;
            _userManager = userManager;
        }

        private string UserId => _userManager.GetUserId(User)!;
        private bool IsAdmin => User.IsInRole(IdentitySeeder.AdminRole);

        // GET /Rental : toutes les locations (admin)
        [Authorize(Roles = IdentitySeeder.AdminRole)]
        public async Task<IActionResult> Index() => View(await _rentals.GetAllRentalsAsync());

        // POST /Rental/Louer/5
        [HttpPost("Rental/Louer/{movieId:int}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Louer(int movieId)
        {
            var result = await _rentals.RentAsync(movieId, UserId);
            if (!result.Success)
            {
                TempData["Error"] = result.Error;
                return RedirectToAction("Details", "Movie", new { id = movieId });
            }

            TempData["Success"] = "Film loué avec succès.";
            return RedirectToAction(nameof(MesLocations));
        }

        // GET /Rental/MesLocations : uniquement les locations de l'utilisateur courant
        public async Task<IActionResult> MesLocations() => View(await _rentals.GetMyRentalsAsync(UserId));

        // GET /Rental/Details/3 (Q11 : propriété vérifiée par le service)
        public async Task<IActionResult> Details(int id)
        {
            var rental = await _rentals.GetRentalDetailsAsync(id, UserId, IsAdmin);
            return rental is null ? NotFound() : View(rental);
        }

        // POST /Rental/Return/3
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Return(int id, string? returnTo)
        {
            var result = await _rentals.ReturnAsync(id, UserId, IsAdmin);
            if (result.Success)
                TempData["Success"] = "Retour enregistré.";
            else
                TempData["Error"] = result.Error;

            return returnTo == "admin" && IsAdmin ? RedirectToAction(nameof(Index)) : RedirectToAction(nameof(MesLocations));
        }
    }
}
