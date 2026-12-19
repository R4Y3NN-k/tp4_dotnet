using AspCoreFirstApp.Models;
using AspCoreFirstApp.Repositories;
using AspCoreFirstApp.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Services
{
    // Toutes les requêtes LINQ portant une règle métier sont ici (syntaxe méthode).
    public class MovieService : IMovieService
    {
        private static readonly string[] SortKeys = { "id", "id_desc", "name", "name_desc", "genre", "genre_desc" };

        private readonly IMovieRepository _movies;
        private readonly IGenericRepository<Genre> _genres;

        public MovieService(IMovieRepository movies, IGenericRepository<Genre> genres)
        {
            _movies = movies;
            _genres = genres;
        }

        private IQueryable<Movie> Movies => _movies.Query().AsNoTracking();

        // 1. Films d'un genre choisi par l'utilisateur.
        public Task<List<Movie>> GetByGenreChoiceAsync(Guid genreId) =>
            Movies.Include(m => m.Genre)
                  .Where(m => m.GenreId == genreId)
                  .OrderBy(m => m.Name)
                  .ToListAsync();

        // 2. Tous les films par nom croissant, puis par genre.
        public Task<List<Movie>> GetAllSortedByNameThenGenreAsync() =>
            Movies.Include(m => m.Genre)
                  .OrderBy(m => m.Name)
                  .ThenBy(m => m.Genre!.Name)
                  .ToListAsync();

        // 3. Films par GenreId (repository spécifique).
        public Task<List<Movie>> GetByGenreIdAsync(Guid genreId) => _movies.GetByGenreAsync(genreId);

        // 4. Films (disponibles) d'un genre, triés et paginés : exécution DIFFÉRÉE.
        private IQueryable<Movie> BuildMoviesQuery(MovieQuery q)
        {
            IQueryable<Movie> query = Movies.Include(m => m.Genre);
            if (q.OnlyAvailable)
                query = query.Where(m => m.IsAvailable);
            if (q.GenreId is Guid genreId)
                query = query.Where(m => m.GenreId == genreId);

            var sort = SortKeys.Contains(q.SortOrder) ? q.SortOrder : "name";
            return sort switch
            {
                "id" => query.OrderBy(m => m.Id),
                "id_desc" => query.OrderByDescending(m => m.Id),
                "name_desc" => query.OrderByDescending(m => m.Name).ThenBy(m => m.Id),
                "genre" => query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Name).ThenBy(m => m.Id),
                "genre_desc" => query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Name).ThenBy(m => m.Id),
                _ => query.OrderBy(m => m.Name).ThenBy(m => m.Id),
            };
        }

        public Task<PaginatedList<Movie>> GetMoviesPagedAsync(MovieQuery q) =>
            PaginatedList<Movie>.CreateAsync(BuildMoviesQuery(q), Math.Max(1, q.Page), Math.Clamp(q.PageSize, 1, 50));

        public string GetMoviesPagedSql(MovieQuery q)
        {
            var page = Math.Max(1, q.Page);
            var size = Math.Clamp(q.PageSize, 1, 50);
            return BuildMoviesQuery(q).Skip((page - 1) * size).Take(size).ToQueryString();
        }

        // 4 (contre-exemple) : ToList() placé trop tôt -> exécution IMMÉDIATE,
        // tri et pagination faits en mémoire après avoir chargé toutes les lignes.
        public Task<EarlyToListDemo> GetAvailableByGenreEarlyToListAsync(Guid genreId, int page, int pageSize)
        {
            var filtered = Movies.Include(m => m.Genre).Where(m => m.IsAvailable && m.GenreId == genreId);
            var sql = filtered.ToQueryString();
            var allRows = filtered.ToList();
            var pageItems = allRows.OrderBy(m => m.Name).Skip((page - 1) * pageSize).Take(pageSize).ToList();
            return Task.FromResult(new EarlyToListDemo(sql, allRows.Count, pageItems));
        }

        // 5. Projection : seules les colonnes utiles, sans exposer l'entité.
        public Task<List<MovieListItemVm>> GetMovieListAsync() =>
            Movies.OrderBy(m => m.Name)
                  .Select(m => new MovieListItemVm(m.Id, m.Name, m.Genre!.Name, m.IsAvailable))
                  .ToListAsync();

        // 6. Nombre de films par genre (genres vides inclus), effectif décroissant.
        public async Task<List<GenreCountVm>> GetMovieCountByGenreAsync()
        {
            var rows = await _genres.Query().AsNoTracking()
                .GroupJoin(Movies, g => g.Id, m => m.GenreId, (g, movies) => new { g, movies })
                .SelectMany(x => x.movies.DefaultIfEmpty(), (x, m) => new { x.g.Id, x.g.Name, MovieId = (int?)m!.Id })
                .GroupBy(x => new { x.Id, x.Name })
                .Select(grp => new { grp.Key.Id, grp.Key.Name, Count = grp.Count(x => x.MovieId != null) })
                .OrderByDescending(x => x.Count)
                .ThenBy(x => x.Name)
                .ToListAsync();

            return rows.Select(r => new GenreCountVm(r.Id, r.Name, r.Count)).ToList();
        }

        // 7. Filtres optionnels composés dynamiquement (Where chaînés sur un IQueryable).
        public Task<List<MovieListItemVm>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable)
        {
            IQueryable<Movie> query = Movies;

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var kw = keyword.Trim().ToLower();
                query = query.Where(m => m.Name.ToLower().Contains(kw));   // insensible à la casse
            }
            if (genreId is Guid g)
                query = query.Where(m => m.GenreId == g);
            if (onlyAvailable)
                query = query.Where(m => m.IsAvailable);

            return query.OrderBy(m => m.Name)
                        .Select(m => new MovieListItemVm(m.Id, m.Name, m.Genre!.Name, m.IsAvailable))
                        .ToListAsync();
        }

        public Task<Movie?> GetDetailsAsync(int id) =>
            Movies.Include(m => m.Genre).FirstOrDefaultAsync(m => m.Id == id);

        public async Task CreateAsync(Movie movie)
        {
            movie.IsAvailable = true;   // non saisi par l'utilisateur
            await _movies.AddAsync(movie);
            await _movies.SaveChangesAsync();
        }

        public async Task<bool> UpdateAsync(int id, string name, Guid genreId)
        {
            var movie = await _movies.GetByIdAsync(id);
            if (movie is null)
                return false;

            movie.Name = name;
            movie.GenreId = genreId;
            await _movies.SaveChangesAsync();
            return true;
        }

        public async Task<string?> DeleteAsync(int id)
        {
            var movie = await _movies.GetByIdAsync(id);
            if (movie is null)
                return null;

            // Rental.MovieId est une référence logique (autre base) : aucune FK ne protège le film.
            if (!movie.IsAvailable)
                return "Ce film est actuellement loué : enregistrez son retour avant de le supprimer.";

            _movies.Remove(movie);
            await _movies.SaveChangesAsync();
            return null;
        }
    }
}
