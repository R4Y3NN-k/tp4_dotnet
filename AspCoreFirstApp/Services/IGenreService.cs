using AspCoreFirstApp.Models;

namespace AspCoreFirstApp.Services
{
    public interface IGenreService
    {
        Task<List<Genre>> GetAllAsync();
        Task<bool> ExistsAsync(Guid id);
        Task CreateAsync(Genre genre);
        Task<bool> CanDeleteGenreAsync(Guid genreId);   // I.5 n°8
        Task<string?> DeleteAsync(Guid genreId);
    }
}
