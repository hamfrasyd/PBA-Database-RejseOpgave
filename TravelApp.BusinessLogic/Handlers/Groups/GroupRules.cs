using TravelApp.BusinessLogic.Auth;
using TravelApp.BusinessLogic.DTOs.Groups;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Models.Groups;

namespace TravelApp.BusinessLogic.Handlers.Groups
{
    public static class GroupRules
    {
        public static async Task<TravelGroupDTO> RequireManagerAsync(IUnitOfWork unitOfWork, int groupId, ICurrentUser currentUser, bool ownerOnly = false)
        {
            TravelGroupDTO group = await unitOfWork.Groups.GetGroupByIdAsync(groupId) ?? throw new TravelAppNotFoundException("Group was not found.");
            if (currentUser.IsSystemAdmin)
            {
                return group;
            }

            GroupRole? role = group.Members.FirstOrDefault(member => member.UserId == currentUser.UserId)?.Role;

            bool callerCanManageGroup = role == GroupRole.Owner || (ownerOnly is false && role == GroupRole.Moderator);
            if (callerCanManageGroup is false)
            {
                throw new TravelAppForbiddenException("You do not have permission to manage this group.");
            }
            return group;
        }
    }
}
