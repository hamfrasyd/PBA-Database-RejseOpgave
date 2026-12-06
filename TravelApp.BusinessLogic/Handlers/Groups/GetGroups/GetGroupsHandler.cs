using TravelApp.BusinessLogic.Auth;
using TravelApp.BusinessLogic.Handlers.Groups;
using TravelApp.BusinessLogic.Models.Groups;
using TravelApp.BusinessLogic.DTOs.Groups;
using TravelApp.BusinessLogic.Interfaces;

namespace TravelApp.BusinessLogic.Handlers.Groups
{
    ///<summary>Handles the retrieval of groups.</summary>
    public class GetGroupsHandler
    {
        private readonly IUnitOfWorkFactory _unitOfWorkFactory;
        private readonly ICurrentUser _currentUser;
        /// <summary>Initializes a new GetGroupsHandler instance.</summary>
        public GetGroupsHandler(IUnitOfWorkFactory unitOfWorkFactory, ICurrentUser currentUser)
        {
            _unitOfWorkFactory = unitOfWorkFactory;
            _currentUser = currentUser;
        }

        /// <summary>Retrieves all groups.</summary>
        public async Task<List<GetGroupsResponse>> GetGroupsAsync()
        {
            await using IUnitOfWork unitOfWork = _unitOfWorkFactory.Create();
            List<TravelGroupDTO> groups = await unitOfWork.Groups.GetAllGroupsAsync();
            groups = groups.Where(group => group.IsPrivate is false || _currentUser.IsSystemAdmin || group.Members.Any(member => member.UserId == _currentUser.UserId)).ToList();
            foreach (var group in groups)
            {
                foreach (var trip in group.Trips.ToList())
                {
                    var access = await unitOfWork.Trips.GetAccessInfoAsync(trip.TripId, _currentUser.UserId);
                    bool tripIsHiddenFromCurrentUser = _currentUser.IsSystemAdmin is false && access?.IsParticipant is not true && access?.IsPublic is not true;
                    if (tripIsHiddenFromCurrentUser)
                    {
                        group.Trips.Remove(trip);
                    }
                }
            }

            List<GetGroupsResponse> responses = groups
                .Select(group => new GetGroupsResponse
                {
                    Id = group.Id,
                    Name = group.Name,
                    Description = group.Description,
                    IsPrivate = group.IsPrivate,
                    Members = group.Members
                        .Select(member => new GetGroupsMember
                        {
                            UserId = member.UserId,
                            Role = member.Role,
                            Name = member.Name
                        })
                        .ToList(),
                    Trips = group.Trips
                        .Select(trip => new GetGroupsTrip
                        {
                            TripId = trip.TripId,
                            Name = trip.Name
                        })
                        .ToList()
                })
                .ToList();

            return responses;
        }
    }
}
