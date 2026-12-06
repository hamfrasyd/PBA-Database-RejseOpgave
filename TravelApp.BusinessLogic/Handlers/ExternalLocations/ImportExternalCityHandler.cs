using TravelApp.BusinessLogic.Interfaces;
using TravelApp.BusinessLogic.Models.Locations;

namespace TravelApp.BusinessLogic.Handlers.ExternalLocations
{
    public class ImportExternalCityHandler(IUnitOfWorkFactory unitOfWorkFactory, GetExternalCityAndCountryHandler externalLocations)
    {
        public async Task<int> ImportAsync(int externalCityId)
        {
            await using IUnitOfWork unitOfWork = unitOfWorkFactory.Create();

            City? city = await unitOfWork.Locations.FindExternalCityAsync(externalCityId);

            if (city is not null)
            {
                return city.Id;
            }
            var location = await externalLocations.GetExternalCityAndCountryFromId(externalCityId);

            city = await unitOfWork.Locations.FindOrCreateCityAsync(location);

            await unitOfWork.CommitAsync();

            return city.Id;
        }
    }
}
