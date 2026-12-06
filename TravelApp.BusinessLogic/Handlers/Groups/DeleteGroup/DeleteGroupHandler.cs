using TravelApp.BusinessLogic.Auth;
using TravelApp.BusinessLogic.Handlers.Groups;
using TravelApp.BusinessLogic.Models.Groups;
using TravelApp.BusinessLogic.Interfaces;

namespace TravelApp.BusinessLogic.Handlers.Groups.DeleteGroup
{
    /// <summary>Handles the delete group operation.</summary>
    public class DeleteGroupHandler
    {
        private readonly IUnitOfWorkFactory _unitOfWorkFactory;
        private readonly ICurrentUser _currentUser;

        /// <summary>Initializes a new DeleteGroupHandler instance.</summary>
        public DeleteGroupHandler(IUnitOfWorkFactory unitOfWorkFactory, ICurrentUser currentUser)
        {
            _unitOfWorkFactory = unitOfWorkFactory;
            _currentUser = currentUser;
        }

        /// <summary>Deletes a group.</summary>
        public async Task DeleteGroupAsync(int groupId)
        {
            await using IUnitOfWork unitOfWork = _unitOfWorkFactory.Create();
            await GroupRules.RequireManagerAsync(unitOfWork, groupId, _currentUser, ownerOnly: true);

            await unitOfWork.Groups.DeleteGroupAsync(groupId);

            await unitOfWork.CommitAsync();
        }
    }
}