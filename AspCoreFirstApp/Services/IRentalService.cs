using AspCoreFirstApp.ViewModels;

namespace AspCoreFirstApp.Services
{
    public interface IRentalService
    {
        // II.5 : scénario « un client connecté loue un film ».
        Task<RentalResult> RentAsync(int movieId, string userId);
        Task<RentalResult> ReturnAsync(int rentalId, string userId, bool isAdmin);
        Task<List<RentalHistoryItemVm>> GetMyRentalsAsync(string userId);

        // Q11 : contrôle de propriété fait ici, côté service.
        Task<RentalHistoryItemVm?> GetRentalDetailsAsync(int rentalId, string userId, bool isAdmin);

        // I.6 / Q4 : historique d'un client (deux contextes, deux requêtes, pas de N+1).
        Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId);
        Task<List<RentalRow>> GetAllRentalsAsync();

        // I.5 n°9 à 12
        Task<List<RentalHistoryItemVm>> GetLastRentalsAsync(int customerId, int n);
        Task<List<MostRentedVm>> GetMostRentedMoviesAsync(int top);
        Task<List<MovieListItemVm>> GetNeverRentedMoviesAsync();
        Task<double> GetAverageRentalsPerCustomerAsync();
    }
}
