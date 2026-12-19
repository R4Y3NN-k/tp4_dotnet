using AspCoreFirstApp.Models;
using AspCoreFirstApp.Repositories;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Services
{
    public class GenreService : IGenreService
    {
        private readonly IGenericRepository<Genre> _genres;

        public GenreService(IGenericRepository<Genre> genres) => _genres = genres;

        public Task<List<Genre>> GetAllAsync() =>
            _genres.Query().AsNoTracking().OrderBy(g => g.Name).ToListAsync();

        public Task<bool> ExistsAsync(Guid id) => _genres.Query().AnyAsync(g => g.Id == id);

        public async Task CreateAsync(Genre genre)
        {
            await _genres.AddAsync(genre);
            await _genres.SaveChangesAsync();
        }

        // 8. Vrai uniquement si le genre ne contient aucun film (All + Any).
        public Task<bool> CanDeleteGenreAsync(Guid genreId) =>
            _genres.Query()
                   .Where(g => g.Id == genreId)
                   .AllAsync(g => !g.Movies.Any());

        public async Task<string?> DeleteAsync(Guid genreId)
        {
            var genre = await _genres.GetByIdAsync(genreId);
            if (genre is null)
                return "Ce genre n'existe pas.";
            if (!await CanDeleteGenreAsync(genreId))
                return "Impossible de supprimer ce genre : il contient encore des films.";

            _genres.Remove(genre);
            await _genres.SaveChangesAsync();
            return null;
        }
    }
}
