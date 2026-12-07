using System;
using System.Linq;
using MvcMovie.Data;
using MvcMovie.Models;

namespace MvcMovie.Services;

public class RecommendationService
{
    private readonly MvcMovieContext _context;

    public RecommendationService(MvcMovieContext context)
    {
        _context = context;
    }

    public UserRecommendationViewModel? GetRecommendationsForUser(int userId)
    {
        var user = _context.AppUser.FirstOrDefault(u => u.Id == userId);

        if (user == null)
        {
            return null;
        }

        var allMovies = _context.Movie.ToList();
        var allRatings = _context.UserRating.ToList();

        var userRatings = allRatings
            .Where(r => r.UserId == userId)
            .ToList();

        var ratedMovieIds = userRatings
            .Select(r => r.MovieId)
            .ToHashSet();

        var moviesById = allMovies.ToDictionary(m => m.Id);

        // Find the genre in which the user rated the most movies.
        var favoriteGenre = userRatings
            .Where(r => moviesById.ContainsKey(r.MovieId) &&
                        !string.IsNullOrWhiteSpace(moviesById[r.MovieId].Genre))
            .GroupBy(r => moviesById[r.MovieId].Genre!)
            .OrderByDescending(g => g.Count())
            .ThenByDescending(g => g.Average(r => r.Stars))
            .Select(g => g.Key)
            .FirstOrDefault() ?? "None";

        // Calculate the average stars for each movie using all users' ratings.
        var ratingsByMovie = allRatings
            .GroupBy(r => r.MovieId)
            .ToDictionary(g => g.Key, g => g.ToList());

        // Find movies in the favorite genre that this user has not rated.
        var recommendations = allMovies
            .Where(m => !ratedMovieIds.Contains(m.Id) &&
                        string.Equals(
                            m.Genre,
                            favoriteGenre,
                            StringComparison.OrdinalIgnoreCase))
            .Select(m =>
            {
                var movieRatings = ratingsByMovie.TryGetValue(m.Id, out var list)
                    ? list
                    : null;

                var averageStars = movieRatings != null && movieRatings.Count > 0
                    ? Math.Round(movieRatings.Average(r => r.Stars), 1)
                    : 0.0;

                var count = movieRatings?.Count ?? 0;

                return new RecommendedMovieItem
                {
                    Title = m.Title ?? "Untitled",
                    Genre = m.Genre ?? "Unknown",
                    AverageStars = averageStars,
                    RatingCount = count
                };
            })
            .OrderByDescending(m => m.AverageStars)
            .ThenByDescending(m => m.RatingCount)
            .ThenBy(m => m.Title)
            .Take(2)
            .ToList();

        return new UserRecommendationViewModel
        {
            UserId = user.Id,
            UserName = user.Name,
            FavoriteGenre = favoriteGenre,
            Recommendations = recommendations
        };
    }
}
