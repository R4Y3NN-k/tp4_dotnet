using AspCoreFirstApp.Models;
using AspCoreFirstApp.ViewModels;

namespace AspCoreFirstApp.Services
{
    public record MovieReviewsResult(List<MovieReview> Reviews, double? Average, int Count);

    public interface IReviewService
    {
        Task<MovieReviewsResult> GetForMovieAsync(int movieId);
        Task AddAsync(int movieId, ReviewInput input);
    }
}
