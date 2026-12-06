using TravelApp.BusinessLogic.Auth;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Models.Posts;
using TravelApp.BusinessLogic.Models.Users;

namespace TravelApp.BusinessLogic.Handlers.Posts.GetPost
{
    /// <summary>Handles the get post operation.</summary>
    public class GetPostHandler
    {
        private readonly IUnitOfWorkFactory _unitOfWorkFactory;
        private readonly ICurrentUser _currentUser;
        /// <summary>Initializes a new GetPostHandler instance.</summary>
        public GetPostHandler(IUnitOfWorkFactory unitOfWorkFactory, ICurrentUser currentUser)
        {
            _unitOfWorkFactory = unitOfWorkFactory;
            _currentUser = currentUser;
        }

        /// <summary>Retrieves post.</summary>
        public async Task<GetPostResponse> GetPostAsync(int id)
        {
            await using IUnitOfWork unitOfWork = _unitOfWorkFactory.Create();

            Post? postFromDb = await unitOfWork.Posts.GetPostByIdAsync(id);

            if (postFromDb is null)
            {
                throw new TravelAppNotFoundException($"Post {id} was not found.");
            }

            TravelUser? author = postFromDb.User;
            if (author is null)
            {
                throw new TravelAppNotFoundException($"User for post {id} was not found.");
            }

            if (author.IsPrivate)
            {
                AccessRules.RequireCurrentUserIsOwnerOrAdminWhenProfileIsPrivate(_currentUser, author.Id, true);
            }
            GetPostResponse response = new GetPostResponse
            {
                Id = postFromDb.Id,
                UserId = author.Id,
                Content = postFromDb.Content
            };

            return response;
        }
    }
}
