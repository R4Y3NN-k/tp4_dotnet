using AspCoreFirstApp.Models;
using AspCoreFirstApp.Repositories;
using AspCoreFirstApp.ViewModels;

namespace AspCoreFirstApp.Services
{
    public class ReviewService : IReviewService
    {
        private readonly IReviewRepository _reviews;

        public ReviewService(IReviewRepository reviews) => _reviews = reviews;

        public async Task<MovieReviewsResult> GetForMovieAsync(int movieId)
        {
            var reviews = await _reviews.GetByMovieAsync(movieId);
            // Le calcul (règle métier) est fait dans le service, pas dans le repository.
            double? average = reviews.Count == 0 ? null : reviews.Average(r => r.Rating);
            return new MovieReviewsResult(reviews, average, reviews.Count);
        }

        public Task AddAsync(int movieId, ReviewInput input) =>
            _reviews.AddAsync(new MovieReview
            {
                MovieId = movieId,
                Author = input.Author.Trim(),
                Rating = input.Rating,
                Comment = string.IsNullOrWhiteSpace(input.Comment) ? null : input.Comment.Trim(),
                Tags = (input.Tags ?? string.Empty)
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList(),
                CreatedAt = DateTime.UtcNow
            });
    }
}
