using AspCoreFirstApp.Data;
using AspCoreFirstApp.Models;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Services
{
    public record RentalResult(bool Success, string? Error = null)
    {
        public static RentalResult Ok() => new(true);
        public static RentalResult Fail(string error) => new(false, error);
    }

    // Location = deux écritures dans deux bases (CinemaDb puis RentalDb) : pas de transaction commune.
    // 1) concurrence optimiste sur Movie.IsAvailable, 2) compensation si la 2e écriture échoue.
    public class RentalService
    {
        private readonly ApplicationDbContext _catalog;
        private readonly RentalDbContext _rentals;
        private readonly ILogger<RentalService> _logger;

        public RentalService(ApplicationDbContext catalog, RentalDbContext rentals, ILogger<RentalService> logger)
        {
            _catalog = catalog;
            _rentals = rentals;
            _logger = logger;
        }

        public async Task<RentalResult> RentAsync(int movieId, int customerId)
        {
            if (!await _rentals.Customers.AnyAsync(c => c.Id == customerId))
                return RentalResult.Fail("Ce client n'existe pas.");

            var movie = await _catalog.Movies.FirstOrDefaultAsync(m => m.Id == movieId);
            if (movie is null)
                return RentalResult.Fail("Ce film n'existe pas.");
            if (!movie.IsAvailable)
                return RentalResult.Fail("Ce film est déjà loué.");

            // UPDATE Movies SET IsAvailable = 0 WHERE Id = @id AND IsAvailable = 1
            movie.IsAvailable = false;
            try
            {
                await _catalog.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return RentalResult.Fail("Ce film vient d'être loué par quelqu'un d'autre.");
            }

            try
            {
                _rentals.Rentals.Add(new Rental { MovieId = movieId, CustomerId = customerId, RentedAt = DateTime.UtcNow });
                await _rentals.SaveChangesAsync();
                return RentalResult.Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Échec de l'enregistrement de la location du film {MovieId}", movieId);
                await CompensateAsync(movie);
                return RentalResult.Fail("La location n'a pas pu être enregistrée. Le film est de nouveau disponible.");
            }
        }

        public async Task<RentalResult> ReturnAsync(int rentalId)
        {
            var rental = await _rentals.Rentals.FindAsync(rentalId);
            if (rental is null)
                return RentalResult.Fail("Cette location n'existe pas.");

            _rentals.Rentals.Remove(rental);
            await _rentals.SaveChangesAsync();

            var movie = await _catalog.Movies.FindAsync(rental.MovieId);
            if (movie is null)
                return RentalResult.Ok();

            movie.IsAvailable = true;
            try
            {
                await _catalog.SaveChangesAsync();
                return RentalResult.Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Location {RentalId} supprimée mais film {MovieId} non remis disponible", rentalId, movie.Id);
                return RentalResult.Fail("Le retour est enregistré mais le film n'a pas pu être remis disponible.");
            }
        }

        private async Task CompensateAsync(Movie movie)
        {
            movie.IsAvailable = true;
            try
            {
                await _catalog.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogCritical(ex, "Compensation impossible : le film {MovieId} reste indisponible sans location", movie.Id);
            }
        }
    }
}
