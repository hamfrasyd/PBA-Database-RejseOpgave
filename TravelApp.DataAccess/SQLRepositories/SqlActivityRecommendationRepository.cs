using Microsoft.EntityFrameworkCore;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Models.Activities;
using TravelApp.DataAccess.SQLRepositories.EntityFramework;

namespace TravelApp.DataAccess.SQLRepositories
{
    /// <summary>Provides SQL-based persistence for activity recommendations.</summary>
    public class SqlActivityRecommendationRepository : IActivityRecommendationRepository
    {
        private readonly TravelAppContext _context;

        /// <summary>Initializes a new repository instance.</summary>
        public SqlActivityRecommendationRepository(TravelAppContext context)
        {
            _context = context;
        }

        /// <inheritdoc/>
        public async Task AddAsync(ActivityRecommendation recommendation, int userId, int cityId, int activityId)
        {
            // The recommended activity must belong to the requested city.
            bool activityBelongsToCity = await _context.ActivityEntities.AnyAsync(activity => activity.Id == activityId && EF.Property<int>(activity, "CityId") == cityId);

            if (!activityBelongsToCity)
            {
                throw new TravelAppValidationException("The recommended activity does not exist in the requested city.");
            }

            // Stage the insertion. Unit of Work saves the changes later.
            await _context.ActivityRecommendationEntities.AddAsync(recommendation);

            // Set the foreign keys through the configured shadow properties.
            var entry = _context.Entry(recommendation);

            entry.Property<int>("UserId").CurrentValue = userId;
            entry.Property<int>("CityId").CurrentValue = cityId;
            entry.Property<int>("ActivityId").CurrentValue = activityId;
        }

        /// <inheritdoc/>
        public async Task<ActivityRecommendation?> GetLatestAsync(int userId, int cityId)
        {
            return await _context.ActivityRecommendationEntities
                .AsNoTracking()
                .Include(recommendation => recommendation.Activity)
                .Include(recommendation => recommendation.City)
                .Where(recommendation =>
                    EF.Property<int>(recommendation, "UserId") == userId &&
                    EF.Property<int>(recommendation, "CityId") == cityId)
                .OrderByDescending(recommendation =>
                    recommendation.CreatedAtUtc)
                .ThenByDescending(recommendation => recommendation.Id)
                .FirstOrDefaultAsync();
        }
    }
}