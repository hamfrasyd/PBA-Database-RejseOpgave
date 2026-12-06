using TravelApp.BusinessLogic.Auth;
using TravelApp.BusinessLogic.Handlers.Groups;
using TravelApp.BusinessLogic.Models.Groups;
using System;
using System.Collections.Generic;
using System.Text;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using TravelApp.BusinessLogic.Interfaces;

namespace TravelApp.BusinessLogic.Handlers.Groups.RemoveGroupTrips
{
    /// <summary>Handles removing trips from an existing travel group.</summary>
    public class RemoveGroupTripsHandler
    {
        private readonly IUnitOfWorkFactory _unitOfWorkFactory;
        private readonly ICurrentUser _currentUser;

        /// <summary>Initializes a new RemoveGroupTripsHandler instance.</summary>
        public RemoveGroupTripsHandler(IUnitOfWorkFactory unitOfWorkFactory, ICurrentUser currentUser)
        {
            _unitOfWorkFactory = unitOfWorkFactory;
            _currentUser = currentUser;
        }

        /// <summary>Removes trips from group.</summary>
        public async Task RemoveGroupTripsAsync(int groupId, RemoveGroupTripsRequest request)
        {
            if (groupId <= 0)
            {
                throw new TravelAppValidationException("Group id is invalid");
            }

            await using IUnitOfWork unitOfWork = _unitOfWorkFactory.Create();
            await GroupRules.RequireManagerAsync(unitOfWork, groupId, _currentUser);

            await unitOfWork.Groups.RemoveGroupTripsAsync(groupId, request.ToBeRemovedTrips);

            await unitOfWork.CommitAsync();
        }
    }
}
