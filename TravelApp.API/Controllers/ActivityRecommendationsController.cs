using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TravelApp.API.DatabaseSelection;
using TravelApp.API.ExceptionFilters;
using TravelApp.BusinessLogic.DTOs.Activities;
using TravelApp.BusinessLogic.Handlers.Activities.GenerateActivityRecommendation;
using TravelApp.BusinessLogic.Handlers.Activities.GetActivityRecommendation;

namespace TravelApp.API.Controllers
{
    /// <summary>Exposes personal activity recommendations using SQL.</summary>
    [ApiController]
    [Authorize]
    [UseSqlDatabase]
    [Route("api/cities/{cityId:int}/activity-recommendations")]
    public class ActivityRecommendationsController : ControllerBase
    {
        #region POST - Generate and save recommendation

        /// <summary>Generates and saves a recommendation for the current user.</summary>
        // POST api/cities/{cityId}/activity-recommendations
        [HttpPost]
        [ProducesResponseType(typeof(ActivityRecommendationDTO), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status503ServiceUnavailable)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<ActivityRecommendationDTO>> Generate([FromRoute] int cityId, [FromServices] GenerateActivityRecommendationHandler handler, [FromServices] IWebHostEnvironment environment, [FromServices] IConfiguration configuration, CancellationToken cancellationToken)
        {
            // Reject disabled generation before querying the database.
            if (!environment.IsDevelopment() || !configuration.GetValue<bool>("AiRecommendations:Enabled"))
            {
                return StatusCode(
                    StatusCodes.Status503ServiceUnavailable,
                    new ErrorResponse
                    {
                        Error = "AI recommendations are disabled."
                    });
            }

            ActivityRecommendationDTO result = await handler.GenerateAsync(cityId, cancellationToken);

            return StatusCode(StatusCodes.Status201Created, result);
        }

        #endregion

        #region GET - Latest saved recommendation

        /// <summary>Gets the current user's latest saved recommendation.</summary>
        // GET api/cities/{cityId}/activity-recommendations/latest
        [HttpGet("latest")]
        [ProducesResponseType(typeof(ActivityRecommendationDTO), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<ActivityRecommendationDTO>> GetLatest([FromRoute] int cityId, [FromServices] GetActivityRecommendationHandler handler)
        {
            ActivityRecommendationDTO result =await handler.GetLatestAsync(cityId);

            return Ok(result);
        }

        #endregion
    }
}