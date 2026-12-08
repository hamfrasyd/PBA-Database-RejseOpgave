using TravelApp.BusinessLogic.Models.Activities;

namespace TravelApp.BusinessLogic.Interfaces
{
    /// <summary>Defines persistence operations for activity recommendations.</summary>
    public interface IActivityRecommendationRepository
    {
        /// <summary>Stages a recommendation for insertion.</summary>
        Task AddAsync(ActivityRecommendation recommendation, int userId, int cityId, int activityId);

        /// <summary>Gets the user's latest saved recommendation for a city.</summary>
        Task<ActivityRecommendation?> GetLatestAsync(int userId, int cityId);
    }
}