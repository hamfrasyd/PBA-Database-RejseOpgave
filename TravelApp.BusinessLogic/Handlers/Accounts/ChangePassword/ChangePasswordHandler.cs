using TravelApp.BusinessLogic.Auth;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using TravelApp.BusinessLogic.Interfaces;
using System.ComponentModel.DataAnnotations;

namespace TravelApp.BusinessLogic.Handlers.Accounts.ChangePassword
{
    public class ChangePasswordRequest
    {
        [Required] public string CurrentPassword { get; set; } = string.Empty;
        [Required] public string NewPassword { get; set; } = string.Empty;
    }

    public class ChangePasswordHandler(IUserAccountRepository accounts, ICurrentUser currentUser)
    {
        public async Task ResetPasswordAsync(int userId, string newPassword)
        {
            if (currentUser.IsSystemAdmin is false)
            {
                throw new TravelAppForbiddenException("System administrator privileges are required.");
            }

            if (PasswordValidator.IsValid(newPassword) is false)
            {
                throw new TravelAppValidationException("Password must contain 15–64 characters.");
            }
            await accounts.ResetPasswordAsync(userId, newPassword);
        }

        public async Task ChangePasswordAsync(ChangePasswordRequest request)
        {
            if (PasswordValidator.IsValid(request.NewPassword) is false)
            {
                throw new TravelAppValidationException("Password must contain 15–64 characters.");
            }
            await accounts.ChangePasswordAsync(currentUser.UserId, request.CurrentPassword, request.NewPassword);
        }
    }
}
