using TravelApp.BusinessLogic.Auth;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Models.Trips;
using TravelApp.BusinessLogic.Models.Users;

namespace TravelApp.BusinessLogic.Handlers.Trips.CreateTrip
{
    /// <summary>Creates a trip for the current user.</summary>
    public class CreateTripHandler
    {
        private readonly IUnitOfWorkFactory _unitOfWorkFactory;
        private readonly ICurrentUser _currentUser;
        private readonly TravelApp.BusinessLogic.Handlers.ExternalLocations.ImportExternalCityHandler _importCityHandler;

        /// <summary>Initializes a new instance of the <see cref="CreateTripHandler"/> class.</summary>
        /// <param name="unitOfWorkFactory">The unit of work factory.</param>
        /// <param name="currentUser">The current logged-in user.</param>
        public CreateTripHandler(IUnitOfWorkFactory unitOfWorkFactory, ICurrentUser currentUser, TravelApp.BusinessLogic.Handlers.ExternalLocations.ImportExternalCityHandler importCityHandler)
        {
            _unitOfWorkFactory = unitOfWorkFactory;
            _currentUser = currentUser;
            _importCityHandler = importCityHandler;
        }

        /// <summary>Creates a trip from the request.</summary>
        /// <param name="request">The trip details to create.</param>
        /// <returns>The created trip.</returns>
        /// <exception cref="TravelAppValidationException">Thrown when the start date is after the end date or the plan notes are empty.</exception>
        /// <exception cref="TravelAppNotFoundException">Thrown when the current user does not exist.</exception>
        public async Task<CreateTripResponse> CreateTripAsync(CreateTripRequest request)
        {
            TripRules.Validate(request.Title, request.StartDate, request.EndDate, request.Status);
            bool cityListsAreMissingOrTooLarge = request.CityIds is null || request.ExternalCityIds is null || request.CityIds.Count + request.ExternalCityIds.Count > 100;
            if (cityListsAreMissingOrTooLarge)
            {
                throw new TravelAppValidationException("Provide up to 100 cities.");
            }

            foreach (int externalCityId in request.ExternalCityIds)
            {
                int importedCityId = await _importCityHandler.ImportAsync(externalCityId);
                request.CityIds.Add(importedCityId);
            }

            bool citySelectionIsInvalid = request.CityIds.Count == 0 || request.CityIds.Count > 100 || request.CityIds.Distinct().Count() != request.CityIds.Count;
            if (citySelectionIsInvalid)
            {
                throw new TravelAppValidationException("Provide 1–100 distinct cities.");
            }

            if (request.StartDate > request.EndDate)
            {
                throw new TravelAppValidationException("Start date cannot be after end date.");
            }

            bool planNotesArePresentButEmpty = request.PlanNotes is not null && string.IsNullOrWhiteSpace(request.PlanNotes);
            if (planNotesArePresentButEmpty)
            {
                throw new TravelAppValidationException("Trip plan notes cannot be empty.");
            }

            await using IUnitOfWork unitOfWork = _unitOfWorkFactory.Create();

            TravelUser? user = await unitOfWork.Users.GetByIdAsync(_currentUser.UserId);
            if (user is null)
            {
                throw new TravelAppNotFoundException("The current user was not found.");
            }

            Trip trip = new Trip
            {
                StartDate = request.StartDate,
                EndDate = request.EndDate,
                PlanNotes = request.PlanNotes?.Trim(),
                Status = request.Status,
                Title = request.Title.Trim(),
                IsPrivate = request.IsPrivate
            };

            await unitOfWork.Trips.CreateTripForUserAsync(trip, user.Id, request.CityIds);

            await unitOfWork.CommitAsync();

            CreateTripResponse response = new CreateTripResponse
            {
                Id = trip.Id,
                StartDate = trip.StartDate,
                EndDate = trip.EndDate,
                PlanNotes = trip.PlanNotes,
                Status = trip.Status,
                Title = trip.Title,
                IsPrivate = trip.IsPrivate
            };

            return response;
        }
    }
}