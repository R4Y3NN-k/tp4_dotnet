using AspCoreFirstApp.Data;
using AspCoreFirstApp.Models;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Repositories
{
    public class MovieRepository : GenericRepository<Movie>, IMovieRepository
    {
        public MovieRepository(CatalogDbContext db) : base(db) { }

        // Eager loading du Genre (Include = JOIN dans la même requête).
        public Task<List<Movie>> GetByGenreAsync(Guid genreId) =>
            Set.AsNoTracking().Include(m => m.Genre).Where(m => m.GenreId == genreId).ToListAsync();

        public Task<List<Movie>> GetAvailableAsync() =>
            Set.AsNoTracking().Include(m => m.Genre).Where(m => m.IsAvailable).ToListAsync();
    }
}
