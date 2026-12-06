using TravelApp.BusinessLogic.Models.Trips;
using System.ComponentModel.DataAnnotations;

namespace TravelApp.BusinessLogic.Handlers.Trips.CreateTrip
{
    /// <summary>Request to create a trip.</summary>
    public class CreateTripRequest
    {
        [Required, StringLength(128)]
        public string Title { get; set; } = string.Empty;
        public TripStatus Status { get; set; } = TripStatus.Planned;
        public bool IsPrivate { get; set; } = true;
        public List<int> CityIds { get; set; } = [];
        public List<int> ExternalCityIds { get; set; } = [];
        /// <summary>Gets or sets the start date.</summary>
        public DateTime? StartDate { get; set; }
        /// <summary>Gets or sets the end date.</summary>
        public DateTime? EndDate { get; set; }

        /// <summary>Gets or sets the planning notes.</summary>
        [StringLength(1024)]
        public string? PlanNotes { get; set; }
    }
}
