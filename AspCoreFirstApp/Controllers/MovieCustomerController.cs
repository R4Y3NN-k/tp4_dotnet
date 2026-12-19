using AspCoreFirstApp.Data;
using AspCoreFirstApp.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Controllers
{
   
    public class MovieCustomerController : Controller
    {
        private readonly ApplicationDbContext _catalog;
        private readonly RentalDbContext _rentals;

        public MovieCustomerController(ApplicationDbContext catalog, RentalDbContext rentals)
        {
            _catalog = catalog;
            _rentals = rentals;
        }

        
        public async Task<IActionResult> Index(int id = 1)
        {
          
            var movie = await _catalog.Movies.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
            if (movie == null)
            {
                return NotFound();
            }

            
            var customers = await _rentals.Customers
                .AsNoTracking()
                .Where(c => _rentals.Rentals.Any(r => r.CustomerId == c.Id && r.MovieId == id))
                .OrderBy(c => c.Name)
                .ToListAsync();

            return View(new MovieCustomerViewModel { Movie = movie, Customers = customers });
        }

        // GET /MovieCustomer/CustomerDetails/2
        public async Task<IActionResult> CustomerDetails(int id)
        {
            var customer = await _rentals.Customers.FindAsync(id);
            return Content(customer?.Name ?? "Client introuvable");
        }
    }
}
