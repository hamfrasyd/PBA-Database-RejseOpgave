using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TravelApp.API.DatabaseSelection;
using TravelApp.API.ExceptionFilters;
using TravelApp.BusinessLogic.Auth;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using TravelApp.BusinessLogic.Handlers.Accounts.Login;
using TravelApp.BusinessLogic.Handlers.Accounts.Register;
using TravelApp.BusinessLogic.Handlers.Users.GetUserProfile;

namespace TravelApp.API.Controllers
{
    /// <summary>Authenticates local accounts and exposes the current user's profile.</summary>
    [ApiController]
    [Route("api/auth")]
    [UseSqlDatabase]
    public class AuthController : ControllerBase
    {
        private readonly ICurrentUser _currentUser;

        /// <summary>Initializes a new AuthController instance.</summary>
        /// <param name="currentUser">The current logged-in user.</param>
        public AuthController(ICurrentUser currentUser)
        {
            _currentUser = currentUser;
        }

        /// <summary>Verifies local credentials and returns a JWT access token.</summary>
        // POST api/auth/login
        [HttpPost("login")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request, [FromServices] LoginHandler loginHandler)
        {
            LoginResponse? response = await loginHandler.LoginAsync(request);

            if (response is null)
            {
                ActionResult<LoginResponse> problem = Problem(statusCode: 401, title: "Unauthorized", detail: "Invalid user name or password.");

                return problem;
            }

            ActionResult<LoginResponse> actionResult = Ok(response);

            return actionResult;
        }

        /// <summary>Creates a profile and a local login account.</summary>
        // POST api/auth/register
        [HttpPost("register")]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request, [FromServices] RegisterHandler registerHandler)
        {
            int userId = await registerHandler.RegisterAsync(request);
            IActionResult response = Created($"/api/users/{userId}", new { UserId = userId });

            return response;
        }

        /// <summary>Returns the profile of the currently authenticated user.</summary>
        // GET api/auth/me
        [HttpGet("me")]
        [Authorize]
        [ProducesResponseType(typeof(UserProfileResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(UnauthorizedResult), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)] // Thrown from GetUserProfileHandler.
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<UserProfileResponse>> Me([FromServices] GetUserProfileHandler getUserProfileHandler)
        {
            UserProfileResponse result = await getUserProfileHandler.GetUserProfileAsync(_currentUser.UserId);
            ActionResult<UserProfileResponse> response = Ok(result);

            return response;
        }

        [HttpPut("users/{userId:int}/reset-password")]
        [Authorize(Roles = "SystemAdmin")]
        public async Task<IActionResult> ResetPassword(int userId, [FromBody] string newPassword, [FromServices] TravelApp.BusinessLogic.Handlers.Accounts.ChangePassword.ChangePasswordHandler handler)
        {
            await handler.ResetPasswordAsync(userId, newPassword);
            IActionResult response = NoContent();

            return response;
        }

        [HttpPut("change-password")]
        [Authorize]
        public async Task<IActionResult> ChangePassword([FromBody] TravelApp.BusinessLogic.Handlers.Accounts.ChangePassword.ChangePasswordRequest request, [FromServices] TravelApp.BusinessLogic.Handlers.Accounts.ChangePassword.ChangePasswordHandler handler)
        {
            await handler.ChangePasswordAsync(request);
            IActionResult response = NoContent();

            return response;
        }
    }
}