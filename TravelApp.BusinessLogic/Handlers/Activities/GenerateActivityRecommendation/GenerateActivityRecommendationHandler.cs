using TravelApp.BusinessLogic.Auth;
using TravelApp.BusinessLogic.DatabaseSelection;
using TravelApp.BusinessLogic.DTOs.Activities;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Models.Activities;

namespace TravelApp.BusinessLogic.Handlers.Activities.GenerateActivityRecommendation
{
    /// <summary>Generates and saves a personal activity recommendation.</summary>
    public class GenerateActivityRecommendationHandler
    {
        private readonly IUnitOfWorkFactory _unitOfWorkFactory;
        private readonly ICurrentUser _currentUser;
        private readonly IActivityRecommendationAiClient _aiClient;
        private readonly SelectedDatabaseProvider _databaseProvider;

        /// <summary>Initializes a new handler instance.</summary>
        public GenerateActivityRecommendationHandler(IUnitOfWorkFactory unitOfWorkFactory, ICurrentUser currentUser, IActivityRecommendationAiClient aiClient, SelectedDatabaseProvider databaseProvider)
        {
            _unitOfWorkFactory = unitOfWorkFactory;
            _currentUser = currentUser;
            _aiClient = aiClient;
            _databaseProvider = databaseProvider;
        }

        /// <summary>Generates and saves one recommendation for the current user.</summary>
        public async Task<ActivityRecommendationDTO> GenerateAsync(int cityId, CancellationToken cancellationToken = default)
        {
            if (_databaseProvider.Provider != DatabaseProviderTypes.Sql)
            {
                throw new TravelAppValidationException("Activity recommendations are currently supported only for SQL.");
            }

            if (cityId <= 0)
            {
                throw new TravelAppValidationException("CityId must be greater than zero.");
            }

            int userId = _currentUser.UserId;
            ActivityRecommendationInputDTO input;

            // Read the input before calling Ollama.
            await using (var unitOfWork = _unitOfWorkFactory.Create())
            {
                var user = await unitOfWork.Users.GetByIdAsync(userId);

                if (user is null)
                {
                    throw new TravelAppNotFoundException("The current user was not found.");
                }

                var city = await unitOfWork.Locations.GetCityAsync(cityId);

                if (city is null)
                {
                    throw new TravelAppNotFoundException($"City {cityId} was not found.");
                }

                DateOnly today = DateOnly.FromDateTime(DateTime.UtcNow);
                int age = today.Year - user.Birthday.Year;

                if (user.Birthday.AddYears(age) > today)
                {
                    age--;
                }

                if (user.Birthday > today || age > 130)
                {
                    throw new TravelAppValidationException("The user's birthday is invalid.");
                }

                var candidates = await unitOfWork.ActivityRecommendations.GetCandidateActivitiesAsync(cityId);

                if (candidates.Count == 0)
                {
                    throw new TravelAppValidationException("No activities are available in this city.");
                }

                var history = await unitOfWork.ActivityRecommendations.GetActivityHistoryAsync(userId);

                input = new ActivityRecommendationInputDTO
                {
                    Age = age,
                    CityId = city.Id,
                    CityName = city.Name,
                    Candidates = candidates,
                    History = history
                };
            }

            // No database context or transaction is held during generation.
            GeneratedActivityRecommendationDTO generated;

            try
            {
                generated = await _aiClient.GenerateAsync(input, cancellationToken);
            }
            catch (HttpRequestException exception)
            {
                throw new TravelAppAiUnavailableException("AI-tjenesten er utilgængelig. Kontrollér, at Ollama kører, og prøv igen.", exception);
            }
            catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
            {
                // Handle a timeout without intercepting cancellation by the caller.
                throw new TravelAppAiUnavailableException("AI-tjenesten svarede ikke inden for tidsgrænsen. Prøv igen.", exception);
            }
            var selectedActivity = input.Candidates.FirstOrDefault(activity => activity.Id == generated.ActivityId);

            if (selectedActivity is null)
            {
                throw new InvalidOperationException("The AI selected an activity outside the candidate list.");
            }

            // Do not start saving if the request has already been cancelled.
            cancellationToken.ThrowIfCancellationRequested();

            var recommendation = new ActivityRecommendation
            {
                Reason = generated.Reason,
                AgeAtGeneration = input.Age,
                ModelName = generated.ModelName,
                PromptVersion = generated.PromptVersion
            };

            // Save only after the AI response has been validated.
            await using (var unitOfWork = _unitOfWorkFactory.Create())
            {
                await unitOfWork.ActivityRecommendations.AddAsync(recommendation, userId, cityId, generated.ActivityId);

                await unitOfWork.CommitAsync();
            }

            return new ActivityRecommendationDTO
            {
                Id = recommendation.Id,
                CityId = input.CityId,
                CityName = input.CityName,
                ActivityId = selectedActivity.Id,
                ActivityName = selectedActivity.Name,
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