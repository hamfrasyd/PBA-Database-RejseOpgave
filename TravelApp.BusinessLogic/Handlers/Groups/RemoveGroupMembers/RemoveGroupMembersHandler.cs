using TravelApp.BusinessLogic.Auth;
using TravelApp.BusinessLogic.Handlers.Groups;
using TravelApp.BusinessLogic.Models.Groups;
using System;
using System.Collections.Generic;
using System.Text;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using TravelApp.BusinessLogic.Handlers.Groups.UpdateGroupMembers;
using TravelApp.BusinessLogic.Interfaces;

namespace TravelApp.BusinessLogic.Handlers.Groups.UpdateGroupMember
{
    /// <summary>Handles removing members from an existing travel group.</summary>
    public class RemoveGroupMembersHandler
    {
        private readonly IUnitOfWorkFactory _unitOfWorkFactory;
        private readonly ICurrentUser _currentUser;

        /// <summary>Initializes a new UpdateGroupMembersHandler instance.</summary>
        /// <param name="unitOfWorkFactory">The factory used to create units of work.</param>
        public RemoveGroupMembersHandler(IUnitOfWorkFactory unitOfWorkFactory, ICurrentUser currentUser)
        {
            _unitOfWorkFactory = unitOfWorkFactory;
            _currentUser = currentUser;
        }

        /// <summary>Removes members from group.</summary>
        public async Task RemoveGroupMembersAsync(int groupId, RemoveGroupMembersRequest request)
        {
            if (groupId <= 0)
            {
                throw new TravelAppValidationException("Group id is invalid");
            }

            await using IUnitOfWork unitOfWork = _unitOfWorkFactory.Create();
            var group = await GroupRules.RequireManagerAsync(unitOfWork, groupId, _currentUser);

            bool removalIncludesOwner = group.Members.Any(member => request.ToBeRemovedMembers.Contains(member.UserId) && member.Role == GroupRole.Owner);
            if (removalIncludesOwner)
            {
                throw new TravelAppConflictException("Transfer group ownership before removing its owner.");
            }
            await unitOfWork.Groups.RemoveGroupMembersAsync(groupId, request.ToBeRemovedMembers);

            await unitOfWork.CommitAsync();
        }
    }
}
