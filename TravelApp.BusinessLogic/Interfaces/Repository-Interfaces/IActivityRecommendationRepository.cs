using TravelApp.BusinessLogic.Models.Activities;
using TravelApp.BusinessLogic.DTOs.Activities;

namespace TravelApp.BusinessLogic.Interfaces
{
    /// <summary>Defines persistence operations for activity recommendations.</summary>
    public interface IActivityRecommendationRepository
    {
        /// <summary>Stages a recommendation for insertion.</summary>
        Task AddAsync(ActivityRecommendation recommendation, int userId, int cityId, int activityId);

        /// <summary>Gets the user's latest saved recommendation for a city.</summary>
        Task<ActivityRecommendation?> GetLatestAsync(int userId, int cityId);

        /// <summary>Gets up to 50 candidate activities in the requested city.</summary>
        Task<List<ActivityDTO>> GetCandidateActivitiesAsync(int cityId);

        /// <summary>Gets up to 20 activity summaries from the user's completed trips.</summary>
        Task<List<ActivityHistoryDTO>> GetActivityHistoryAsync(int userId);
    }
}