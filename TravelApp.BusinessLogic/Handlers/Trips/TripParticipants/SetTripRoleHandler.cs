using TravelApp.BusinessLogic.Auth;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using TravelApp.BusinessLogic.Handlers.Trips.ManageTripRelations;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Models.Trips;

namespace TravelApp.BusinessLogic.Handlers.Trips.TripParticipants
{
    public class SetTripRoleHandler(IUnitOfWorkFactory unitOfWorkFactory, ICurrentUser currentUser)
    {
        public async Task SetRoleAsync(int tripId, int userId, TripRole role)
        {
            if (Enum.IsDefined(role) is false)
            {
                throw new TravelAppValidationException("Invalid trip role.");
            }

            await using IUnitOfWork unitOfWork = unitOfWorkFactory.Create();
            await TripAccessHelper.EnsureOwnerAsync(unitOfWork, tripId, currentUser);
            var access = await unitOfWork.Trips.GetAccessInfoAsync(tripId, userId);
            if (access?.IsParticipant is not true)
            {
                throw new TravelAppNotFoundException("Trip participant was not found.");
            }

            bool ownerRoleWouldChange = access.IsOwner && role != TripRole.Owner;
            if (ownerRoleWouldChange)
            {
                throw new TravelAppConflictException("Transfer ownership to another participant.");
            }

            if (access.IsOwner is false)
            {
                await unitOfWork.Trips.SetParticipantRoleAsync(tripId, userId, role);
            }
            await unitOfWork.CommitAsync();
        }
    }
}
