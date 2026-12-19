using System.Linq.Expressions;

namespace AspCoreFirstApp.Repositories
{
    public interface IGenericRepository<T> where T : class
    {
        Task<List<T>> GetAllAsync();
        Task<T?> GetByIdAsync(params object[] keyValues);
        Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate);
        Task AddAsync(T entity);
        void Update(T entity);
        void Remove(T entity);

        // Accès composable pour les requêtes LINQ écrites dans les services (règle I.5).
        IQueryable<T> Query();

        // Q2 : c'est le service qui décide quand valider (une fois par opération métier).
        Task<int> SaveChangesAsync();
    }
}
