using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TravelApp.BusinessLogic.DTOs.ExternalLocations;
using TravelApp.BusinessLogic.Handlers.ExternalLocations;
using TravelApp.BusinessLogic.Handlers.ExternalLocations.SearchExternalCities;

namespace TravelApp.API.Controllers
{
    [ApiController, Route("api/external-locations")]
    public class ExternalLocationsController : ControllerBase
    {
        [HttpGet("cities"), AllowAnonymous]
        public async Task<IActionResult> Search([FromQuery] SearchExternalCitiesRequest request, [FromServices] SearchExternalCitiesHandler handler)
        {
            List<ExternalCityDTO> cities = await handler.SearchCitiesAsync(request);
            IActionResult response = Ok(cities);

            return response;
        }
        [HttpPost("cities/{externalCityId:int}/import"), AllowAnonymous]
        public async Task<IActionResult> Import(int externalCityId, [FromServices] ImportExternalCityHandler handler)
        {
            int cityId = await handler.ImportAsync(externalCityId);
            IActionResult response = Ok(cityId);

            return response;
        }
    }
}
