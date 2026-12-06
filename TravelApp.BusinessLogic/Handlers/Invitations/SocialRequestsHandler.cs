using TravelApp.BusinessLogic.Auth;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using TravelApp.BusinessLogic.Handlers.Groups;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Models.Friendships;
using TravelApp.BusinessLogic.Models.Invitations;

namespace TravelApp.BusinessLogic.Handlers.Invitations
{
    public record SocialRequestResponse(int Id, int SenderId, int ReceiverId, int? GroupId, InvitationStatus Status, DateTime CreatedAt, DateTime? RespondedAt);

    public class SocialRequestsHandler(IUnitOfWorkFactory unitOfWorkFactory, ICurrentUser currentUser)
    {
        public async Task<int> SendAsync(int receiverId, int? groupId = null)
        {
            if (receiverId == currentUser.UserId)
            {
                throw new TravelAppValidationException("You cannot invite yourself.");
            }

            await using IUnitOfWork unitOfWork = unitOfWorkFactory.Create();
            bool receiverExists = await unitOfWork.Users.UserExistsAsync(receiverId);
            if (receiverExists is false)
            {
                throw new TravelAppNotFoundException("User was not found.");
            }

            SocialRequest request = await StageAsync(unitOfWork, receiverId, groupId);
            await unitOfWork.CommitAsync();
            // Return the request identifier through the staged entity, not a second query.
            return request.Id;
        }

        public async Task<SocialRequest> StageAsync(IUnitOfWork unitOfWork, int receiverId, int? groupId)
        {
            if (receiverId == currentUser.UserId)
            {
                throw new TravelAppValidationException("You cannot invite yourself.");
            }

            bool receiverExists = await unitOfWork.Users.UserExistsAsync(receiverId);
            if (receiverExists is false)
            {
                throw new TravelAppNotFoundException("User was not found.");
            }

            if (groupId.HasValue)
            {
                var group = await GroupRules.RequireManagerAsync(unitOfWork, groupId.Value, currentUser);
                bool receiverIsAlreadyAMember = group.Members.Any(member => member.UserId == receiverId);
                if (receiverIsAlreadyAMember)
                {
                    throw new TravelAppConflictException("User is already a group member.");
                }
            }
            else
            {
                bool friendshipAlreadyExists = await unitOfWork.Friendships.FriendshipExistsAsync(currentUser.UserId, receiverId);
                if (friendshipAlreadyExists)
                {
                    throw new TravelAppConflictException("Users are already friends.");
                }
            }

            SocialRequest request = new SocialRequest { SenderId = currentUser.UserId, ReceiverId = receiverId, GroupId = groupId, CreatedAt = DateTime.UtcNow };
            bool pendingRequestExists = await unitOfWork.SocialRequests.PendingExistsAsync(request);
            if (pendingRequestExists)
            {
                throw new TravelAppConflictException("A request is already pending.");
            }

            await unitOfWork.SocialRequests.AddAsync(request);
            return request;
        }

        public async Task<List<SocialRequestResponse>> GetMineAsync(int pageNumber, int pageSize)
        {
            bool paginationIsInvalid = pageNumber < 1 || pageSize is < 1 or > 100;
            if (paginationIsInvalid)
            {
                throw new TravelAppValidationException("Invalid pagination.");
            }

            await using IUnitOfWork unitOfWork = unitOfWorkFactory.Create();
            List<SocialRequest> requests = await unitOfWork.SocialRequests.GetForUserAsync(currentUser.UserId, pageNumber, pageSize);
            List<SocialRequestResponse> responses = requests.Select(request => new SocialRequestResponse(request.Id, request.SenderId, request.ReceiverId, request.GroupId, request.Status, request.CreatedAt, request.RespondedAt)).ToList();

            return responses;
        }

        public async Task RespondAsync(int id, InvitationStatus status)
        {
            bool statusIsNotAValidResponse = status is not (InvitationStatus.Accepted or InvitationStatus.Rejected or InvitationStatus.Cancelled);
            if (statusIsNotAValidResponse)
            {
                throw new TravelAppValidationException("Invalid response.");
            }

            await using IUnitOfWork unitOfWork = unitOfWorkFactory.Create();
            SocialRequest request = await unitOfWork.SocialRequests.GetAsync(id) ?? throw new TravelAppNotFoundException("Request was not found.");
            bool currentUserCanRespond = currentUser.IsSystemAdmin || (status == InvitationStatus.Cancelled ? request.SenderId == currentUser.UserId : request.ReceiverId == currentUser.UserId);
            if (currentUserCanRespond is false)
            {
                throw new TravelAppForbiddenException("You cannot respond to this request.");
            }

            if (request.Status != InvitationStatus.Pending)
            {
                throw new TravelAppConflictException("Request is no longer pending.");
            }

            if (status == InvitationStatus.Accepted)
            {
                if (request.GroupId.HasValue)
                {
                    await unitOfWork.Groups.AddGroupMembersAsync(request.GroupId.Value, [request.ReceiverId]);
                }
                else
                {
                    bool friendshipAlreadyExists = await unitOfWork.Friendships.FriendshipExistsAsync(request.SenderId, request.ReceiverId);
                    if (friendshipAlreadyExists)
                    {
                        throw new TravelAppConflictException("Users are already friends.");
                    }

                    Friendship friendship = new Friendship { StartDate = DateTime.UtcNow };
                    await unitOfWork.Friendships.AddAsync(friendship, request.SenderId, request.ReceiverId);
                }
            }

            request.Status = status;
            request.RespondedAt = DateTime.UtcNow;
            await unitOfWork.SocialRequests.UpdateAsync(request);
            await unitOfWork.CommitAsync();
        }
    }
}
