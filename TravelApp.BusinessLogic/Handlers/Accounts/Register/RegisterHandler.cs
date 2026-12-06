using TravelApp.BusinessLogic.Auth;
using TravelApp.BusinessLogic.DTOs.Accounts;
using TravelApp.BusinessLogic.Exceptions.SpecificCustomException;
using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Models.Locations;
using TravelApp.BusinessLogic.Models.Users;

namespace TravelApp.BusinessLogic.Handlers.Accounts.Register
{
    /// <summary>Validates registration and creates a local user account.</summary>
    public sealed class RegisterHandler(IUnitOfWorkFactory unitOfWorkFactory, IUserAccountRepository userAccountRepository, TravelApp.BusinessLogic.Handlers.ExternalLocations.ImportExternalCityHandler importCityHandler)
    {
        /// <summary>Registers a user and returns the new profile ID.</summary>
        public async Task<int> RegisterAsync(RegisterRequest request)
        {
            UserNameValidator.Validate(request.UserName?.Trim());
            if (PasswordValidator.IsValid(request.Password) is false)
            {
                throw new TravelAppValidationException("Adgangskoden skal være på 15–64 tegn.");
            }

            DateTime now = DateTime.UtcNow;
            DateOnly today = DateOnly.FromDateTime(now);
            DateOnly birthday = request.Birthday ?? throw new TravelAppValidationException("Angiv en fødselsdato.");

            if (birthday > today)
            {
                throw new TravelAppValidationException("Fødselsdatoen må ikke ligge i fremtiden.");
            }

            if (request.ExternalCityId.HasValue)
            {
                request.CityId = await importCityHandler.ImportAsync(request.ExternalCityId.Value);
            }
            await using IUnitOfWork unitOfWork = unitOfWorkFactory.Create();

            City? city = await unitOfWork.Locations.GetCityByIdAsync(request.CityId);
            if (city is null)
            {
                throw new TravelAppValidationException($"Byen med id {request.CityId} findes ikke.");
            }

            var profile = new TravelUser
            {
                FirstName = request.FirstName.Trim(),
                LastName = request.LastName.Trim(),
                Birthday = birthday,
                IsPrivate = request.IsPrivate,
                CreatedAt = now
            };

            CreateUserAccountDto account = new CreateUserAccountDto
            {
                UserName = request.UserName.Trim(),
                Password = request.Password
            };
            int userId = await userAccountRepository.CreateAsync(profile, request.CityId, account);

            return userId;
        }
    }
}