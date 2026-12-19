using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.ViewModels
{
    // « C'est à vous » 3 : une page de résultats + les infos de navigation.
    public class PaginatedList<T> : List<T>
    {
        public int PageIndex { get; }
        public int PageSize { get; }
        public int TotalCount { get; }
        public int TotalPages { get; }

        public bool HasPreviousPage => PageIndex > 1;
        public bool HasNextPage => PageIndex < TotalPages;

        private PaginatedList(List<T> items, int totalCount, int pageIndex, int pageSize, int totalPages)
        {
            TotalCount = totalCount;
            PageIndex = pageIndex;
            PageSize = pageSize;
            TotalPages = totalPages;
            AddRange(items);
        }

        // Deux requêtes SQL : SELECT COUNT(*) puis SELECT ... ORDER BY ... OFFSET @p ROWS FETCH NEXT @n ROWS ONLY.
        // La source doit déjà être triée, sinon OFFSET/FETCH ne donne pas des pages stables.
        public static async Task<PaginatedList<T>> CreateAsync(IQueryable<T> source, int pageIndex, int pageSize)
        {
            var count = await source.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(count / (double)pageSize));
            pageIndex = Math.Clamp(pageIndex, 1, totalPages);

            var items = await source
                .Skip((pageIndex - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PaginatedList<T>(items, count, pageIndex, pageSize, totalPages);
        }
    }
}
