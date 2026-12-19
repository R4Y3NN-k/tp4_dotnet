using AspCoreFirstApp.Models;

namespace AspCoreFirstApp.ViewModels
{
    // Paramètres de la liste paginée des films (I.4 n°4).
    public record MovieQuery(Guid? GenreId, bool OnlyAvailable, string SortOrder, int Page, int PageSize);

    // I.5 n°5 : projection, l'entité Movie n'est pas exposée.
    public record MovieListItemVm(int Id, string Name, string GenreName, bool IsAvailable);

    // I.5 n°6
    public record GenreCountVm(Guid GenreId, string GenreName, int MovieCount);

    // I.5 n°10
    public record MostRentedVm(int MovieId, string Title, int RentalCount);

    // I.5 n°4 : démonstration du ToList() placé trop tôt.
    public record EarlyToListDemo(string Sql, int RowsLoaded, List<Movie> PageItems);

    public class LinqDemoViewModel
    {
        public Guid? GenreId { get; set; }
        public string? Keyword { get; set; }
        public bool OnlyAvailable { get; set; }
        public int CustomerId { get; set; } = 1;
        public List<Genre> Genres { get; set; } = new();

        public List<Movie> ByGenreChoice { get; set; } = new();        // 1
        public List<Movie> SortedByNameThenGenre { get; set; } = new(); // 2
        public List<Movie> ByGenreId { get; set; } = new();             // 3
        public PaginatedList<Movie>? AvailablePage { get; set; }        // 4
        public string AvailablePageSql { get; set; } = "";              // 4 : différée
        public EarlyToListDemo? EarlyToList { get; set; }               // 4 : immédiate
        public List<MovieListItemVm> MovieList { get; set; } = new();   // 5
        public List<GenreCountVm> CountByGenre { get; set; } = new();   // 6
        public List<MovieListItemVm> SearchResults { get; set; } = new(); // 7
        public Dictionary<string, bool> CanDeleteGenre { get; set; } = new(); // 8
        public List<RentalHistoryItemVm> LastRentals { get; set; } = new();   // 9
        public List<MostRentedVm> MostRented { get; set; } = new();     // 10
        public List<MovieListItemVm> NeverRented { get; set; } = new(); // 11
        public double AverageRentalsPerCustomer { get; set; }           // 12
    }
}
