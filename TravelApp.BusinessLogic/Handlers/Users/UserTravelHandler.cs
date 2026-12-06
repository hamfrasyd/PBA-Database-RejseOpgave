using TravelApp.BusinessLogic.Auth;
using TravelApp.BusinessLogic.DTOs.Locations;
using TravelApp.BusinessLogic.DTOs.Pagination;
using TravelApp.BusinessLogic.DTOs.Trips;
using TravelApp.BusinessLogic.DTOs.Users;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using TravelApp.BusinessLogic.Handlers.ExternalLocations;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Models.Trips;
using TravelApp.BusinessLogic.Models.Users;

namespace TravelApp.BusinessLogic.Handlers.Users
{
    public class UserTravelHandler(IUnitOfWorkFactory unitOfWorkFactory, ICurrentUser currentUser, ImportExternalCityHandler importCityHandler)
    {
        private async Task EnsureCanViewAsync(IUnitOfWork unitOfWork, int userId)
        {
            TravelUser user = await unitOfWork.Users.GetByIdAsync(userId) ?? throw new TravelAppNotFoundException("User was not found.");
            AccessRules.RequireCurrentUserIsOwnerOrAdminWhenProfileIsPrivate(currentUser, userId, user.IsPrivate);
        }

        public async Task<List<CityDTO>> GetVisitedCitiesAsync(int userId)
        {
            await using IUnitOfWork unitOfWork = unitOfWorkFactory.Create();
            await EnsureCanViewAsync(unitOfWork, userId);
            List<CityDTO> visitedCities = await unitOfWork.Users.GetVisitedCitiesAsync(userId, currentUser.UserId, currentUser.IsSystemAdmin);

            return visitedCities;
        }

        public async Task<TravelStatisticsDTO> GetStatisticsAsync(int userId)
        {
            await using IUnitOfWork unitOfWork = unitOfWorkFactory.Create();
            await EnsureCanViewAsync(unitOfWork, userId);
            TravelStatisticsDTO statistics = await unitOfWork.Users.GetTravelStatisticsAsync(userId, currentUser.UserId, currentUser.IsSystemAdmin);

            return statistics;
        }

        public async Task<PagedResultDTO<TripSummaryDTO>> GetHistoryAsync(int userId, int pageNumber, int pageSize)
        {
            bool paginationIsInvalid = pageNumber < 1 || pageSize is < 1 or > 100;
            if (paginationIsInvalid)
            {
                throw new TravelAppValidationException("Invalid pagination.");
            }

            await using IUnitOfWork unitOfWork = unitOfWorkFactory.Create();
            await EnsureCanViewAsync(unitOfWork, userId);
            PagedResultDTO<TripSummaryDTO> history = await unitOfWork.Trips.GetSummariesByUserAsync(userId, null, null, pageNumber, pageSize, currentUser.UserId, currentUser.IsSystemAdmin, TripStatus.Completed);

            return history;
        }

        public async Task SetHomeCityAsync(int userId, int externalCityId)
        {
            AccessRules.RequireCurrentUserIsOwnerOrAdmin(currentUser, userId);
            int cityId = await importCityHandler.ImportAsync(externalCityId);
            await using IUnitOfWork unitOfWork = unitOfWorkFactory.Create();
            await unitOfWork.Users.SetHomeCityAsync(userId, cityId);
            await unitOfWork.CommitAsync();
        }
    }
}
