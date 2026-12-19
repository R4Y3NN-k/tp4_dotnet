using AspCoreFirstApp.Models;
using AspCoreFirstApp.ViewModels;

namespace AspCoreFirstApp.Services
{
    public interface IMovieService
    {
        // I.4
        Task<List<Movie>> GetByGenreChoiceAsync(Guid genreId);          // 1
        Task<List<Movie>> GetAllSortedByNameThenGenreAsync();           // 2
        Task<List<Movie>> GetByGenreIdAsync(Guid genreId);              // 3
        Task<PaginatedList<Movie>> GetMoviesPagedAsync(MovieQuery query); // 4 (et liste des films)
        string GetMoviesPagedSql(MovieQuery query);                     // 4 : ToQueryString()
        Task<EarlyToListDemo> GetAvailableByGenreEarlyToListAsync(Guid genreId, int page, int pageSize); // 4 : ToList trop tôt

        // I.5
        Task<List<MovieListItemVm>> GetMovieListAsync();                // 5
        Task<List<GenreCountVm>> GetMovieCountByGenreAsync();           // 6
        Task<List<MovieListItemVm>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable); // 7

        // CRUD utilisé par MovieController
        Task<Movie?> GetDetailsAsync(int id);
        Task CreateAsync(Movie movie);
        Task<bool> UpdateAsync(int id, string name, Guid genreId);
        Task<string?> DeleteAsync(int id);
    }
}
