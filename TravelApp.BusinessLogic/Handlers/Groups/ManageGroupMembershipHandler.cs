using TravelApp.BusinessLogic.Auth;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Models.Groups;

namespace TravelApp.BusinessLogic.Handlers.Groups
{
    public class ManageGroupMembershipHandler(IUnitOfWorkFactory unitOfWorkFactory, ICurrentUser currentUser)
    {
        public async Task SetRoleAsync(int groupId, int userId, GroupRole role)
        {
            if (Enum.IsDefined(role) is false)
            {
                throw new TravelAppValidationException("Invalid group role.");
            }

            await using IUnitOfWork unitOfWork = unitOfWorkFactory.Create();
            var group = await GroupRules.RequireManagerAsync(unitOfWork, groupId, currentUser, ownerOnly: true);
            var member = group.Members.FirstOrDefault(member => member.UserId == userId) ?? throw new TravelAppNotFoundException("Group member was not found.");
            bool ownerRoleWouldChange = member.Role == GroupRole.Owner && role != GroupRole.Owner;
            if (ownerRoleWouldChange)
            {
                throw new TravelAppConflictException("Transfer ownership to another member.");
            }

            if (member.Role != GroupRole.Owner)
            {
                await unitOfWork.Groups.SetMemberRoleAsync(groupId, userId, role);
            }

            await unitOfWork.CommitAsync();
        }

        public async Task LeaveAsync(int groupId)
        {
            await using IUnitOfWork unitOfWork = unitOfWorkFactory.Create();
            var group = await unitOfWork.Groups.GetGroupByIdAsync(groupId) ?? throw new TravelAppNotFoundException("Group was not found.");
            var member = group.Members.FirstOrDefault(member => member.UserId == currentUser.UserId) ?? throw new TravelAppNotFoundException("Group member was not found.");
            if (member.Role == GroupRole.Owner)
            {
                throw new TravelAppConflictException("Transfer ownership or delete the group first.");
            }
            await unitOfWork.Groups.RemoveGroupMembersAsync(groupId, [currentUser.UserId]);
            await unitOfWork.CommitAsync();
        }
    }
}
