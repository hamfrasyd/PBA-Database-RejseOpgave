using TravelApp.BusinessLogic.Auth;
using TravelApp.BusinessLogic.Models.Trips;
using TravelApp.BusinessLogic.DTOs;
using TravelApp.BusinessLogic.DTOs.Pagination;
using TravelApp.BusinessLogic.DTOs.Trips;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using TravelApp.BusinessLogic.Handlers.Trips.TripCity;
using TravelApp.BusinessLogic.Interfaces;

namespace TravelApp.BusinessLogic.Handlers.Trips.GetTrip
{
    /// <summary>Returns trip summaries across all users.</summary>
    public class GetAllTripsHandler
    {
        private readonly IUnitOfWorkFactory _unitOfWorkFactory;
        private readonly ICurrentUser _currentUser;

        /// <summary>Initializes a new instance of the <see cref="GetAllTripsHandler"/> class.</summary>
        public GetAllTripsHandler(IUnitOfWorkFactory unitOfWorkFactory, ICurrentUser currentUser)
        {
            _unitOfWorkFactory = unitOfWorkFactory;
            _currentUser = currentUser;
        }

        /// <summary>Returns a paginated list of all trips.</summary>
        public async Task<PagedResultDTO<GetTripsResponse>> GetAllTripsAsync(int? countryId = null, int? continentId = null, TripStatus? status = null, int pageNumber = 1, int pageSize = 20)
        {
            bool paginationIsInvalid = pageNumber < 1 || pageSize is < 1 or > 100;
            if (paginationIsInvalid)
            {
                throw new TravelAppValidationException("Page number must be at least 1.");
            }

            await using IUnitOfWork unitOfWork = _unitOfWorkFactory.Create();

            PagedResultDTO<TripSummaryDTO> trips = await unitOfWork.Trips.GetAllSummariesAsync(countryId, continentId, status, pageNumber, pageSize, _currentUser.UserId, _currentUser.IsSystemAdmin);

            PagedResultDTO<GetTripsResponse> response = new PagedResultDTO<GetTripsResponse>
            {
                Items = trips.Items.Select(trip => new GetTripsResponse
                {
                    Id = trip.Id,
                    StartDate = trip.StartDate,
                    EndDate = trip.EndDate,
                    Status = trip.Status,
                    Title = trip.Title,
                    IsPrivate = trip.IsPrivate,
                    PlanNotes = trip.PlanNotes,
                    ExperienceNotes = trip.ExperienceNotes,

                    Cities = trip.Cities.Select(city => new GetTripsCityResponse
                        {
                            Id = city.Id,
                            Name = city.Name
                        }).ToList(),

                    ActivityCount = trip.ActivityCount,
                    ParticipantCount = trip.ParticipantCount,
                    ReviewCount = trip.ReviewCount,
                    AverageStars = trip.AverageStars
                }).ToList(),

                TotalCount = trips.TotalCount,
                PageNumber = trips.PageNumber,
                PageSize = trips.PageSize
            };

            return response;
        }
    }
}
