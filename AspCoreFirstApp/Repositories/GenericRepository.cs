using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Repositories
{
    public class GenericRepository<T> : IGenericRepository<T> where T : class
    {
        protected readonly DbContext Context;
        protected readonly DbSet<T> Set;

        // Q1 : la solution a DEUX DbContext. Chacun est aussi enregistré comme DbContext
        // (Program.cs), et le repository prend celui dont le modèle contient l'entité T.
        public GenericRepository(IEnumerable<DbContext> contexts)
            : this(contexts.SingleOrDefault(c => c.Model.FindEntityType(typeof(T)) is not null)
                   ?? throw new InvalidOperationException(
                       $"Aucun DbContext enregistré ne contient l'entité {typeof(T).Name}."))
        {
        }

        protected GenericRepository(DbContext context)
        {
            Context = context;
            Set = context.Set<T>();
        }

        public Task<List<T>> GetAllAsync() => Set.AsNoTracking().ToListAsync();

        public async Task<T?> GetByIdAsync(params object[] keyValues) => await Set.FindAsync(keyValues);

        public Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate) =>
            Set.AsNoTracking().Where(predicate).ToListAsync();

        public async Task AddAsync(T entity) => await Set.AddAsync(entity);

        public void Update(T entity) => Set.Update(entity);

        public void Remove(T entity) => Set.Remove(entity);

        public IQueryable<T> Query() => Set;

        public Task<int> SaveChangesAsync() => Context.SaveChangesAsync();
    }
}
