using AspCoreFirstApp.Models;
using AspCoreFirstApp.Repositories;
using AspCoreFirstApp.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Services
{
    public class RentalService : IRentalService
    {
        private readonly IGenericRepository<Rental> _rentals;      // RentalDbContext
        private readonly IGenericRepository<Customer> _customerRepo; // RentalDbContext
        private readonly IMovieRepository _movies;                 // CatalogDbContext
        private readonly ICustomerService _customers;
        private readonly ILogger<RentalService> _logger;

        public RentalService(IGenericRepository<Rental> rentals,
                             IGenericRepository<Customer> customerRepo,
                             IMovieRepository movies,
                             ICustomerService customers,
                             ILogger<RentalService> logger)
        {
            _rentals = rentals;
            _customerRepo = customerRepo;
            _movies = movies;
            _customers = customers;
            _logger = logger;
        }

        public async Task<RentalResult> RentAsync(int movieId, string userId)
        {
            int? customerId;
            try
            {
                // Q8 : création paresseuse du Customer si l'inscription n'a pas pu le créer.
                customerId = await _customers.EnsureCustomerForUserAsync(userId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Client introuvable et impossible à créer pour l'utilisateur {UserId}", userId);
                return RentalResult.Fail("Votre fiche client n'a pas pu être créée. Réessayez plus tard.");
            }
            if (customerId is null)
                return RentalResult.Fail("Utilisateur introuvable.");

            var movie = await _movies.GetByIdAsync(movieId);   // entité suivie
            if (movie is null)
                return RentalResult.Fail("Ce film n'existe pas.");

            if (!movie.IsAvailable)
            {
                var alreadyMine = await _rentals.Query().AnyAsync(r =>
                    r.MovieId == movieId && r.CustomerId == customerId && r.ReturnedAt == null);
                return RentalResult.Fail(alreadyMine ? "Vous louez déjà ce film." : "Ce film n'est pas disponible.");
            }

            // Q10 : UPDATE Movies SET IsAvailable = 0 WHERE Id = @id AND IsAvailable = 1
            movie.IsAvailable = false;
            try
            {
                await _movies.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return RentalResult.Fail("Ce film vient d'être loué par un autre client.");
            }

            try
            {
                await _rentals.AddAsync(new Rental { MovieId = movieId, CustomerId = customerId.Value, RentedAt = DateTime.UtcNow });
                await _rentals.SaveChangesAsync();
                return RentalResult.Ok();
            }
            catch (Exception ex)
            {
                // Deux bases = deux transactions : on compense la 1re écriture à la main.
                _logger.LogError(ex, "Échec de l'enregistrement de la location du film {MovieId}", movieId);
                movie.IsAvailable = true;
                try
                {
                    await _movies.SaveChangesAsync();
                }
                catch (Exception compensationError)
                {
                    _logger.LogCritical(compensationError, "Compensation impossible : film {MovieId} indisponible sans location", movieId);
                }
                return RentalResult.Fail("La location n'a pas pu être enregistrée. Le film est de nouveau disponible.");
            }
        }

        public async Task<RentalResult> ReturnAsync(int rentalId, string userId, bool isAdmin)
        {
            var customerId = await _customers.GetCustomerIdAsync(userId);
            var rental = await _rentals.Query()
                .FirstOrDefaultAsync(r => r.Id == rentalId && (isAdmin || r.CustomerId == customerId));
            if (rental is null)
                return RentalResult.Fail("Location introuvable.");
            if (rental.ReturnedAt is not null)
                return RentalResult.Fail("Ce film a déjà été rendu.");

            rental.ReturnedAt = DateTime.UtcNow;
            await _rentals.SaveChangesAsync();

            var movie = await _movies.GetByIdAsync(rental.MovieId);
            if (movie is null)
                return RentalResult.Ok();

            movie.IsAvailable = true;
            try
            {
                await _movies.SaveChangesAsync();
                return RentalResult.Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Retour {RentalId} enregistré mais film {MovieId} non remis disponible", rentalId, movie.Id);
                return RentalResult.Fail("Le retour est enregistré mais le film n'a pas pu être remis disponible.");
            }
        }

        public async Task<List<RentalHistoryItemVm>> GetMyRentalsAsync(string userId)
        {
            var customerId = await _customers.GetCustomerIdAsync(userId);
            return customerId is null ? new List<RentalHistoryItemVm>() : await GetRentalHistoryAsync(customerId.Value);
        }

        public async Task<RentalHistoryItemVm?> GetRentalDetailsAsync(int rentalId, string userId, bool isAdmin)
        {
            // Q11 : la location n'est renvoyée que si elle appartient à l'utilisateur courant (ou à un admin).
            var customerId = await _customers.GetCustomerIdAsync(userId);
            var rental = await _rentals.Query().AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == rentalId && (isAdmin || r.CustomerId == customerId));
            if (rental is null)
                return null;

            var titles = await GetTitlesAsync(new[] { rental.MovieId });
            return ToVm(rental, titles);
        }

        // Q4 : requête 1 sur RentalDb, puis UNE requête sur CatalogDb (WHERE Id IN (...)),
        // « jointure » en mémoire. Pas de requête par location (N+1).
        public async Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId)
        {
            var rentals = await _rentals.Query().AsNoTracking()
                .Where(r => r.CustomerId == customerId)
                .OrderByDescending(r => r.RentedAt)
                .ToListAsync();

            var titles = await GetTitlesAsync(rentals.Select(r => r.MovieId));
            return rentals.Select(r => ToVm(r, titles)).ToList();
        }

        public async Task<List<RentalRow>> GetAllRentalsAsync()
        {
            var rentals = await _rentals.Query().AsNoTracking()
                .Include(r => r.Customer)
                .OrderByDescending(r => r.RentedAt)
                .ToListAsync();

            var titles = await GetTitlesAsync(rentals.Select(r => r.MovieId));
            return rentals
                .Select(r => new RentalRow(r.Id, r.MovieId, Title(titles, r.MovieId), r.Customer?.Name ?? "?", r.RentedAt, r.ReturnedAt))
                .ToList();
        }

        // 9. Les n dernières locations d'un client.
        public async Task<List<RentalHistoryItemVm>> GetLastRentalsAsync(int customerId, int n)
        {
            var rentals = await _rentals.Query().AsNoTracking()
                .Where(r => r.CustomerId == customerId)
                .OrderByDescending(r => r.RentedAt)
                .Take(n)
                .ToListAsync();

            var titles = await GetTitlesAsync(rentals.Select(r => r.MovieId));
            return rentals.Select(r => ToVm(r, titles)).ToList();
        }

        // 10. Films les plus loués (GroupBy + agrégation sur RentalDb, titres depuis CatalogDb).
        public async Task<List<MostRentedVm>> GetMostRentedMoviesAsync(int top)
        {
            var counts = await _rentals.Query()
                .GroupBy(r => r.MovieId)
                .Select(g => new { MovieId = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .ThenBy(x => x.MovieId)
                .Take(top)
                .ToListAsync();

            var titles = await GetTitlesAsync(counts.Select(c => c.MovieId));
            return counts.Select(c => new MostRentedVm(c.MovieId, Title(titles, c.MovieId), c.Count)).ToList();
        }

        // 11. Films jamais loués : identifiants loués (RentalDb) puis NOT IN côté catalogue.
        public async Task<List<MovieListItemVm>> GetNeverRentedMoviesAsync()
        {
            var rentedIds = await _rentals.Query().Select(r => r.MovieId).Distinct().ToListAsync();

            return await _movies.Query().AsNoTracking()
                .Where(m => !rentedIds.Contains(m.Id))
                .OrderBy(m => m.Name)
                .Select(m => new MovieListItemVm(m.Id, m.Name, m.Genre!.Name, m.IsAvailable))
                .ToListAsync();
        }

        // 12. Moyenne du nombre de locations par client (clients sans location inclus).
        public async Task<double> GetAverageRentalsPerCustomerAsync()
        {
            var customers = _customerRepo.Query();
            if (!await customers.AnyAsync())
                return 0;

            return await customers.Select(c => c.Rentals.Count()).AverageAsync();
        }

        private async Task<Dictionary<int, string>> GetTitlesAsync(IEnumerable<int> movieIds)
        {
            var ids = movieIds.Distinct().ToList();
            if (ids.Count == 0)
                return new Dictionary<int, string>();

            return await _movies.Query().AsNoTracking()
                .Where(m => ids.Contains(m.Id))
                .ToDictionaryAsync(m => m.Id, m => m.Name);
        }

        private static string Title(Dictionary<int, string> titles, int movieId) =>
            titles.TryGetValue(movieId, out var name) ? name : $"(film #{movieId} supprimé)";

        private static RentalHistoryItemVm ToVm(Rental r, Dictionary<int, string> titles) =>
            new(r.Id, r.MovieId, Title(titles, r.MovieId), r.RentedAt, r.ReturnedAt);
    }
}
