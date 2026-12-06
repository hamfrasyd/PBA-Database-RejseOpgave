using TravelApp.BusinessLogic.Auth;
using TravelApp.BusinessLogic.Handlers.Groups;
using TravelApp.BusinessLogic.Models.Groups;
using System;
using System.Collections.Generic;
using System.Text;
using TravelApp.BusinessLogic.DTOs.Groups;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Models.Groups;

namespace TravelApp.BusinessLogic.Handlers.Groups.UpdateGroup
{
    /// <summary>Handles the update group operation.</summary>
    public class UpdateGroupHandler
    {
        private readonly IUnitOfWorkFactory _unitOfWorkFactory;
        private readonly ICurrentUser _currentUser;

        /// <summary>Initializes a new UpdatePostHandler instance.</summary>
        public UpdateGroupHandler(IUnitOfWorkFactory unitOfWorkFactory, ICurrentUser currentUser)
        {
            _unitOfWorkFactory = unitOfWorkFactory;
            _currentUser = currentUser;
        }

        /// <summary>Updates a group</summary>
        /// <exception cref="TravelAppValidationException">Thrown when no field is provided or the name or description is empty.</exception>
        public async Task UpdateGroupAsync(int groupId, UpdateGroupRequest request)
        {
            bool noFieldWasProvided = request.Name is null && request.Description is null && request.IsPrivate is null;
            if (noFieldWasProvided)
            {
                throw new TravelAppValidationException("At least one field must be provided.");
            }

            bool nameIsPresentButEmpty = request.Name is not null && string.IsNullOrWhiteSpace(request.Name);
            if (nameIsPresentButEmpty)
            {
                throw new TravelAppValidationException("Group name cannot be empty.");
            }

            bool descriptionIsPresentButEmpty = request.Description is not null && string.IsNullOrWhiteSpace(request.Description);
            if (descriptionIsPresentButEmpty)
            {
                throw new TravelAppValidationException("Group description cannot be empty.");
            }

            await using IUnitOfWork unitOfWork = _unitOfWorkFactory.Create();
            await GroupRules.RequireManagerAsync(unitOfWork, groupId, _currentUser);

            await unitOfWork.Groups.UpdateGroupAsync(new UpdateTravelGroupDTO
            {
                Id = groupId,
                Name = request.Name?.Trim(),
                Description = request.Description?.Trim(),
                IsPrivate = request.IsPrivate
            });

            await unitOfWork.CommitAsync();
        }
    }
}
