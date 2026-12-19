using AspCoreFirstApp.Data;
using AspCoreFirstApp.Models;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace AspCoreFirstApp.Repositories
{
    public class ReviewRepository : IReviewRepository
    {
        private readonly IMongoCollection<MovieReview> _reviews;

        public ReviewRepository(IMongoClient client, IOptions<MongoDbSettings> options)
        {
            var settings = options.Value;
            _reviews = client.GetDatabase(settings.DatabaseName)
                             .GetCollection<MovieReview>(settings.ReviewsCollection);
        }

        public Task<List<MovieReview>> GetByMovieAsync(int movieId) =>
            _reviews.Find(r => r.MovieId == movieId).SortByDescending(r => r.CreatedAt).ToListAsync();

        public Task AddAsync(MovieReview review) => _reviews.InsertOneAsync(review);
    }
}
