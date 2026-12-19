using AspCoreFirstApp.Data;
using AspCoreFirstApp.Models;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace AspCoreFirstApp.Services
{
    // Accès à la collection MongoDB "reviews".
    // Pas de schéma à créer ni de migration : la base et la collection sont créées
    // automatiquement par MongoDB au premier InsertOne.
    public class ReviewService
    {
        private readonly IMongoCollection<MovieReview> _reviews;

        public ReviewService(IMongoClient client, IOptions<MongoDbSettings> options)
        {
            var settings = options.Value;
            _reviews = client
                .GetDatabase(settings.DatabaseName)
                .GetCollection<MovieReview>(settings.ReviewsCollection);
        }

        // Filtre LINQ traduit en requête MongoDB : { movieId: <id> }, tri sur createdAt décroissant.
        public Task<List<MovieReview>> GetByMovieAsync(int movieId) =>
            _reviews.Find(r => r.MovieId == movieId)
                    .SortByDescending(r => r.CreatedAt)
                    .ToListAsync();

        // Écriture d'UN document : atomique par nature, sans transaction explicite.
        public Task CreateAsync(MovieReview review) => _reviews.InsertOneAsync(review);

        // Pipeline d'agrégation : [{ $match: { movieId } }, { $group: { _id: "$movieId", average: { $avg: "$rating" }, count: { $sum: 1 } } }]
        public async Task<RatingStats> GetRatingStatsAsync(int movieId)
        {
            var stats = await _reviews.Aggregate()
                .Match(r => r.MovieId == movieId)
                .Group(r => r.MovieId, g => new { Average = g.Average(r => r.Rating), Count = g.Count() })
                .FirstOrDefaultAsync();

            return stats is null ? new RatingStats(null, 0) : new RatingStats(stats.Average, stats.Count);
        }
    }

    public record RatingStats(double? Average, int Count);
}
