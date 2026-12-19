using AspCoreFirstApp.Models;

namespace AspCoreFirstApp.Repositories
{
    // Q3 : n'hérite PAS d'IGenericRepository<T> (MongoDB : pas de DbContext, pas de SaveChanges,
    // pas d'IQueryable EF, clé ObjectId string, écriture immédiate document par document).
    public interface IReviewRepository
    {
        Task<List<MovieReview>> GetByMovieAsync(int movieId);
        Task AddAsync(MovieReview review);
    }
}
