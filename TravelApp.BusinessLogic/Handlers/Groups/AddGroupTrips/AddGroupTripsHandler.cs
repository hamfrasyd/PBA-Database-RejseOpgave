using TravelApp.BusinessLogic.Auth;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using TravelApp.BusinessLogic.Handlers.Groups;
using TravelApp.BusinessLogic.Handlers.Trips.ManageTripRelations;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Models.Groups;

namespace TravelApp.BusinessLogic.Handlers.Groups.AddGroupTrips
{
    /// <summary>Handles adding trips to an existing travel group.</summary>
    public class AddGroupTripsHandler
    {
        private readonly IUnitOfWorkFactory _unitOfWorkFactory;
        private readonly ICurrentUser _currentUser;

        /// <summary>Initializes a new AddGroupTripsHandler instance.</summary>
        public AddGroupTripsHandler(IUnitOfWorkFactory unitOfWorkFactory, ICurrentUser currentUser)
        {
            _unitOfWorkFactory = unitOfWorkFactory;
            _currentUser = currentUser;
        }

        /// <summary>Adds the given trips to a group.</summary>
        public async Task AddGroupTripsAsync(int groupId, AddGroupTripsRequest request)
        {
            if (groupId <= 0)
            {
                throw new TravelAppValidationException("Group id is invalid");
            }

            await using IUnitOfWork unitOfWork = _unitOfWorkFactory.Create();
            await GroupRules.RequireManagerAsync(unitOfWork, groupId, _currentUser);

            foreach (int tripId in request.ToBeAddedTrips)
            {
                await TripAccessHelper.EnsureCanModifyAsync(unitOfWork, tripId, _currentUser);
            }
            await unitOfWork.Groups.AddGroupTripsAsync(groupId, request.ToBeAddedTrips);

            await unitOfWork.CommitAsync();
        }
    }
}