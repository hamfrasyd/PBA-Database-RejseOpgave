using TravelApp.BusinessLogic.Auth;
using TravelApp.BusinessLogic.DTOs.Trips;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using TravelApp.BusinessLogic.Interfaces;

namespace TravelApp.BusinessLogic.Handlers.Trips.ManageTripRelations
{
    /// <summary>Provides shared access control for trips.</summary>
    public static class TripAccessHelper
    {
        /// <summary>Ensures that the current user can view the trip.</summary>
        public static async Task EnsureCanViewAsync(IUnitOfWork unitOfWork, int tripId, ICurrentUser currentUser)
        {
            await EnsureAccessAsync(unitOfWork, tripId, currentUser, "view");
        }

        /// <summary>Ensures that the current user can modify the trip.</summary>
        public static async Task EnsureCanModifyAsync(IUnitOfWork unitOfWork, int tripId, ICurrentUser currentUser)
        {
            await EnsureAccessAsync(unitOfWork, tripId, currentUser, "modify");
        }

        public static async Task EnsureOwnerAsync(IUnitOfWork unitOfWork, int tripId, ICurrentUser currentUser)
        {
            TripAccessInfoDTO access = await unitOfWork.Trips.GetAccessInfoAsync(tripId, currentUser.UserId) ?? throw new TravelAppNotFoundException("Trip was not found.");
            bool callerCanActAsOwner = access.IsOwner || currentUser.IsSystemAdmin;
            if (callerCanActAsOwner is false)
            {
                throw new TravelAppForbiddenException("Only the trip owner can perform this action.");
            }
        }

        private static async Task EnsureAccessAsync(IUnitOfWork unitOfWork, int tripId, ICurrentUser currentUser, string action)
        {
            TripAccessInfoDTO? access = await unitOfWork.Trips.GetAccessInfoAsync(tripId, currentUser.UserId);

            if (access is null)
            {
                throw new TravelAppNotFoundException($"Trip {tripId} was not found.");
            }

            bool currentUserCanPerformAction = currentUser.IsSystemAdmin || (action == "view" ? access.IsParticipant || access.IsPublic : access.IsOwner || access.IsTripAdmin);
            if (currentUserCanPerformAction is false)
            {
                throw new TravelAppForbiddenException($"You cannot {action} this trip.");
            }
        }
    }
}
