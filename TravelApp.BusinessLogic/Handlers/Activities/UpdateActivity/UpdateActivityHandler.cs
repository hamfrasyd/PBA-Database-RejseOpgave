using TravelApp.BusinessLogic.DTOs.Activities;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using TravelApp.BusinessLogic.Interfaces;

namespace TravelApp.BusinessLogic.Handlers.Activities.UpdateActivity
{
    /// <summary>Handles the update activity use case.</summary>
    public class UpdateActivityHandler
    {
        private readonly IUnitOfWorkFactory _unitOfWorkFactory;

        /// <summary>Initializes a new UpdateActivityHandler instance.</summary>
        /// <param name="unitOfWorkFactory">The unit of work factory.</param>
        public UpdateActivityHandler(IUnitOfWorkFactory unitOfWorkFactory)
        {
            _unitOfWorkFactory = unitOfWorkFactory;
        }

        /// <summary>Updates an activity and returns the persisted result.</summary>
        /// <param name="activityId">The activity identifier.</param>
        /// <param name="request">The updated activity details.</param>
        /// <returns>The updated activity.</returns>
        /// <exception cref="TravelAppNotFoundException">Thrown when the activity does not exist.</exception>
        /// <exception cref="TravelAppValidationException">Thrown when no field is provided, the name or description is empty, or the city does not exist.</exception>
        public async Task<UpdateActivityResponse> UpdateActivityAsync(int activityId, UpdateActivityRequest request)
        {
            bool activityUpdateIsEmpty = request.Name is null && request.Description is null;
            if (activityUpdateIsEmpty)
            {
                throw new TravelAppValidationException("At least one field must be provided.");
            }

            bool nameIsPresentButEmpty = request.Name is not null && string.IsNullOrWhiteSpace(request.Name);
            if (nameIsPresentButEmpty)
            {
                throw new TravelAppValidationException("Activity name cannot be empty.");
            }

            bool descriptionIsPresentButEmpty = request.Description is not null && string.IsNullOrWhiteSpace(request.Description);
            if (descriptionIsPresentButEmpty)
            {
                throw new TravelAppValidationException("Activity description cannot be empty.");
            }

            await using IUnitOfWork unitOfWork = _unitOfWorkFactory.Create();
            
            bool cityExists = await unitOfWork.Locations.CityExistsAsync(request.CityId);
            if (cityExists is false)
            {
                throw new TravelAppValidationException($"City with ID {request.CityId} does not exist.");
            }

            UpdateActivityDTO activityToUpdate = new UpdateActivityDTO
            {
                Id = activityId,
                CityId = request.CityId,
                Name = request.Name?.Trim(),
                Description = request.Description?.Trim()
            };

            bool activityWasFound = await unitOfWork.Activities.UpdateActivityAsync(activityToUpdate);
            if (activityWasFound is false)
            {
                throw new TravelAppNotFoundException($"Activity with ID {activityId} was not found.");
            }

            await unitOfWork.CommitAsync();

            UpdateActivityResponse response = new UpdateActivityResponse
            {
                Id = activityToUpdate.Id,
                CityId = activityToUpdate.CityId,
                Name = activityToUpdate.Name,
                Description = activityToUpdate.Description
            };

            return response;
        }
    }
}