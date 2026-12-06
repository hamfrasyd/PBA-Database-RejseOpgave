using TravelApp.BusinessLogic.Auth;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Models.Posts;

namespace TravelApp.BusinessLogic.Handlers.Posts.GetPosts
{
    /// <summary>Handles the get posts operation.</summary>
    public class GetPostsHandler
    {
        private readonly IUnitOfWorkFactory _unitOfWorkFactory;
        private readonly ICurrentUser _currentUser;
        /// <summary>Initializes a new GetPostHandler instance.</summary>
        public GetPostsHandler(IUnitOfWorkFactory unitOfWorkFactory, ICurrentUser currentUser)
        {
            _unitOfWorkFactory = unitOfWorkFactory;
            _currentUser = currentUser;
        }

        /// <summary>Retrieves posts for a specific user.</summary>
        public async Task<List<GetPostsResponse>> GetPostsByUserIdAsync(int userId)
        {
            await using IUnitOfWork unitOfWork = _unitOfWorkFactory.Create();

            var user = await unitOfWork.Users.GetByIdAsync(userId) ?? throw new TravelAppNotFoundException("User was not found.");
            if (user.IsPrivate)
            {
                AccessRules.RequireCurrentUserIsOwnerOrAdminWhenProfileIsPrivate(_currentUser, userId, true);
            }
            List<Post> posts = await unitOfWork.Posts.GetPostsByUserIdAsync(userId);

            if (posts.Count == 0)
            {
                throw new TravelAppNotFoundException($"Post by user {userId} was not found.");
            }

            List<GetPostsResponse> responses = posts
                .Select(post => new GetPostsResponse
                {
                    Id = post.Id,
                    UserId = post.User.Id,
                    Content = post.Content
                })
                .ToList();

            return responses;
        }
    }
}
