using TravelApp.BusinessLogic.Auth;
using TravelApp.BusinessLogic.DatabaseSelection;
using TravelApp.BusinessLogic.DTOs.Activities;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using TravelApp.BusinessLogic.Interfaces;

namespace TravelApp.BusinessLogic.Handlers.Activities.GetActivityRecommendation
{
    /// <summary>Retrieves a saved recommendation without calling AI.</summary>
    public class GetActivityRecommendationHandler
    {
        private readonly IUnitOfWorkFactory _unitOfWorkFactory;
        private readonly ICurrentUser _currentUser;
        private readonly SelectedDatabaseProvider _databaseProvider;

        /// <summary>Initializes a new handler instance.</summary>
        public GetActivityRecommendationHandler(IUnitOfWorkFactory unitOfWorkFactory, ICurrentUser currentUser, SelectedDatabaseProvider databaseProvider)
        {
            _unitOfWorkFactory = unitOfWorkFactory;
            _currentUser = currentUser;
            _databaseProvider = databaseProvider;
        }

        /// <summary>Gets the current user's latest recommendation for a city.</summary>
        public async Task<ActivityRecommendationDTO> GetLatestAsync(int cityId)
        {
            if (_databaseProvider.Provider != DatabaseProviderTypes.Sql)
            {
                throw new TravelAppValidationException("Activity recommendations are currently supported only for SQL.");
            }

            if (cityId <= 0)
            {
                throw new TravelAppValidationException("CityId must be greater than zero.");
            }

            await using var unitOfWork = _unitOfWorkFactory.Create();

            // Only retrieve recommendations belonging to the current user.
            var recommendation = await unitOfWork.ActivityRecommendations.GetLatestAsync(_currentUser.UserId, cityId);

            if (recommendation is null)
            {
                throw new TravelAppNotFoundException("No saved recommendation was found for this city.");
            }

            if (recommendation.Activity is null || recommendation.City is null)
            {
                throw new InvalidOperationException("The saved recommendation is missing its activity or city.");
            }

            return new ActivityRecommendationDTO
            {
                Id = recommendation.Id,
                CityId = recommendation.City.Id,
                CityName = recommendation.City.Name,
                ActivityId = recommendation.Activity.Id,
                ActivityName = recommendation.Activity.Name,
                Reason = recommendation.Reason,
                AgeAtGeneration = recommendation.AgeAtGeneration,
                CreatedAtUtc = DateTime.SpecifyKind(
                    recommendation.CreatedAtUtc,
                    DateTimeKind.Utc),
                ModelName = recommendation.ModelName,
                PromptVersion = recommendation.PromptVersion
            };
        }
    }
}