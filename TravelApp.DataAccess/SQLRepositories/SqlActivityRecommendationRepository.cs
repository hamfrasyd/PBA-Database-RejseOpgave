using Microsoft.EntityFrameworkCore;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Models.Activities;
using TravelApp.DataAccess.SQLRepositories.EntityFramework;
using TravelApp.BusinessLogic.DTOs.Activities;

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

        /// <inheritdoc/>
        public async Task<List<ActivityDTO>> GetCandidateActivitiesAsync(int cityId)
        {
            // Only activities in the requested city can be recommended.
            // Limit the amount of data sent to the AI model.
            return await _context.ActivityEntities
                .AsNoTracking()
                .Where(activity =>
                    EF.Property<int>(activity, "CityId") == cityId)
                .OrderBy(activity => activity.Id)
                .Take(50)
                .Select(activity => new ActivityDTO
                {
                    Id = activity.Id,
                    CityId = EF.Property<int>(activity, "CityId"),
                    Name = activity.Name,
                    Description = activity.Description
                })
                .ToListAsync();
        }

        /// <inheritdoc/>
        public async Task<List<ActivityHistoryDTO>> GetActivityHistoryAsync(int userId)
        {
            // Select activities on completed trips where the user participated.
            var history = _context.TripActivityEntities
                .AsNoTracking()
                .Where(tripActivity =>
                    tripActivity.Trip != null &&
                    tripActivity.Activity != null &&
                    tripActivity.Trip.IsCompleted &&
                    tripActivity.Trip.TripParticipants.Any(participant =>
                        EF.Property<int>(participant, "UserId") == userId));

            // Aggregate the history in SQL instead of returning each trip separately.
            return await history.GroupBy(tripActivity => new
                {
                    ActivityId = EF.Property<int>(tripActivity, "ActivityId"),
                    Name = tripActivity.Activity!.Name,
                    Description = tripActivity.Activity!.Description
                })
                .Select(group => new ActivityHistoryDTO
                {
                    ActivityId = group.Key.ActivityId,
                    Name = group.Key.Name,
                    Description = group.Key.Description,
                    CompletedTripCount = group.Count()
                })
                .OrderByDescending(activity => activity.CompletedTripCount)
                .ThenBy(activity => activity.ActivityId)
                .Take(20)
                .ToListAsync();
        }
    }
}