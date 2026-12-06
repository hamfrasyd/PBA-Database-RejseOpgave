using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Models.Activities;

namespace TravelApp.BusinessLogic.Handlers.Activities.CreateActivity
{
    /// <summary>Handles the create activity use case.</summary>
    public class CreateActivityHandler
    {
        private readonly IUnitOfWorkFactory _unitOfWorkFactory;

        /// <summary>Initializes a new CreateActivityHandler instance.</summary>
        /// <param name="unitOfWorkFactory">The unit of work factory.</param>
        public CreateActivityHandler(IUnitOfWorkFactory unitOfWorkFactory)
        {
            _unitOfWorkFactory = unitOfWorkFactory;
        }

        /// <summary>Creates an activity and returns the persisted result.</summary>
        /// <param name="request">The activity to create.</param>
        /// <returns>The created activity.</returns>
        /// <exception cref="TravelAppValidationException">Thrown when the city does not exist or the description is empty.</exception>
        public async Task<CreateActivityResponse> CreateActivityAsync(CreateActivityRequest request)
        {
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

            Activity activity = new Activity
            {
                Name = request.Name.Trim(),
                Description = request.Description?.Trim()
            };

            await unitOfWork.Activities.CreateActivityAsync(activity, request.CityId);

            await unitOfWork.CommitAsync();

            CreateActivityResponse response = new CreateActivityResponse
            {
                Id = activity.Id,
                CityId = request.CityId,
                Name = activity.Name,
                Description = activity.Description
            };

            return response;
        }
    }
}