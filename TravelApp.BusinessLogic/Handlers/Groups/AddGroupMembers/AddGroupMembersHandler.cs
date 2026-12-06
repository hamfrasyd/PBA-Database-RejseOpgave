using TravelApp.BusinessLogic.Auth;
using TravelApp.BusinessLogic.Handlers.Groups;
using TravelApp.BusinessLogic.Models.Groups;
using System;
using System.Collections.Generic;
using System.Text;
using TravelApp.BusinessLogic.DTOs.Groups;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using TravelApp.BusinessLogic.Handlers.Groups.CreateGroup;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Models.Groups;

namespace TravelApp.BusinessLogic.Handlers.Groups.AddGroupMembers
{

    /// <summary>Handles adding members to an existing travel group.</summary>
    public class AddGroupMembersHandler
    {
        private readonly IUnitOfWorkFactory _unitOfWorkFactory;
        private readonly ICurrentUser _currentUser;

        /// <summary>Initializes a new AddGroupMembersHandler instance.</summary>
        public AddGroupMembersHandler(IUnitOfWorkFactory unitOfWorkFactory, ICurrentUser currentUser)
        {
            _unitOfWorkFactory = unitOfWorkFactory;
            _currentUser = currentUser;
        }

        /// <summary>Adds the given users as members of a group.</summary>
        public async Task AddGroupMembersAsync(int groupId, AddGroupMembersRequest request)
        {
            if (groupId <= 0)
            {
                throw new TravelAppValidationException("Group id is invalid");
            }

            await using IUnitOfWork unitOfWork = _unitOfWorkFactory.Create();
            await GroupRules.RequireManagerAsync(unitOfWork, groupId, _currentUser);

            var requestHandler = new TravelApp.BusinessLogic.Handlers.Invitations.SocialRequestsHandler(_unitOfWorkFactory, _currentUser);
            foreach (int userId in request.ToBeAddedMembers.Distinct())
            {
                await requestHandler.StageAsync(unitOfWork, userId, groupId);
            }

            await unitOfWork.CommitAsync();
        }
    }
}