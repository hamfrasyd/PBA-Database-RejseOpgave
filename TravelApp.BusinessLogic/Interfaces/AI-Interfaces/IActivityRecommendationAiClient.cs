using TravelApp.BusinessLogic.DTOs.Activities;

namespace TravelApp.BusinessLogic.Interfaces
{
    /// <summary>Defines AI-based generation of activity recommendations.</summary>
    public interface IActivityRecommendationAiClient
    {
        /// <summary>Generates and validates one activity recommendation.</summary>
        Task<GeneratedActivityRecommendationDTO> GenerateAsync(ActivityRecommendationInputDTO input, CancellationToken cancellationToken = default);
    }
}