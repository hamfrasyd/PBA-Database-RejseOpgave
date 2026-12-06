using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TravelApp.BusinessLogic.Handlers.Invitations;
using TravelApp.BusinessLogic.Models.Invitations;

namespace TravelApp.API.Controllers
{
    [ApiController, Authorize, Route("api/social-requests")]
    public class SocialRequestsController : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> GetMine([FromServices] SocialRequestsHandler handler, [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20)
        {
            List<SocialRequestResponse> requests = await handler.GetMineAsync(pageNumber, pageSize);
            IActionResult response = Ok(requests);

            return response;
        }
        [HttpPut("{id:int}/response")]
        public async Task<IActionResult> Respond(int id, [FromQuery] InvitationStatus status, [FromServices] SocialRequestsHandler handler)
        {
            await handler.RespondAsync(id, status);
            IActionResult response = NoContent();

            return response;
        }
    }
}
