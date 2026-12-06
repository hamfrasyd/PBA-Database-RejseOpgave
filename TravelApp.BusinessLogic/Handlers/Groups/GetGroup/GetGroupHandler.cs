using TravelApp.BusinessLogic.Auth;
using TravelApp.BusinessLogic.Handlers.Groups;
using TravelApp.BusinessLogic.Models.Groups;
using TravelApp.BusinessLogic.DTOs.Groups;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using TravelApp.BusinessLogic.Interfaces;

namespace TravelApp.BusinessLogic.Handlers.Group
{
    /// <summary>Handles the retrieval of a specific group.</summary>
    public class GetGroupHandler
    {
        private readonly IUnitOfWorkFactory _unitOfWorkFactory;
        private readonly ICurrentUser _currentUser;

        /// <summary>Initializes a new GetGroupHandler instance.</summary>
        public GetGroupHandler(IUnitOfWorkFactory unitOfWorkFactory, ICurrentUser currentUser)
        {
            _unitOfWorkFactory = unitOfWorkFactory;
            _currentUser = currentUser;
        }

        /// <summary>Retrieves a specific group.</summary>
        public async Task<GetGroupResponse> GetGroupByIdAsync(int groupId)
        {
            await using IUnitOfWork unitOfWork = _unitOfWorkFactory.Create();

            TravelGroupDTO? group = await unitOfWork.Groups.GetGroupByIdAsync(groupId);

            if (group is null)
            {
                throw new TravelAppNotFoundException($"Group {groupId} was not found.");
            }

            bool callerCanViewGroup = group.IsPrivate is false || _currentUser.IsSystemAdmin || group.Members.Any(member => member.UserId == _currentUser.UserId);
            if (callerCanViewGroup is false)
            {
                throw new TravelAppForbiddenException("Group is private.");
            }

            foreach (var trip in group.Trips.ToList())
            {
                var access = await unitOfWork.Trips.GetAccessInfoAsync(trip.TripId, _currentUser.UserId);
                bool tripIsHiddenFromCurrentUser = _currentUser.IsSystemAdmin is false && access?.IsParticipant is not true && access?.IsPublic is not true;
                if (tripIsHiddenFromCurrentUser)
                {
                    group.Trips.Remove(trip);
                }
            }

            GetGroupResponse response = new GetGroupResponse
            {
                Id = group.Id,
                Name = group.Name,
                Description = group.Description,
                IsPrivate = group.IsPrivate,
                Members = group.Members
                    .Select(member => new GetGroupMember
                    {
                        UserId = member.UserId,
                        Role = member.Role,
                        Name = member.Name
                    })
                    .ToList(),
                Trips = group.Trips
                    .Select(trip => new GetGroupTrip
                    {
                        TripId = trip.TripId,
                        Name = trip.Name
                    })
                    .ToList()
            };

            return response;
        }
    }
}
