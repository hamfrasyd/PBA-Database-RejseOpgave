using TravelApp.BusinessLogic.Models.Trips;
namespace TravelApp.BusinessLogic.Handlers.Trips.TripParticipants
{
    /// <summary>Describes a participant on a trip.</summary>
    public class GetTripParticipantResponse
    {
        /// <summary>Gets or sets the user identifier.</summary>
        public int Id { get; set; }
        public TripRole Role { get; set; }

        /// <summary>Gets or sets the participant's full name.</summary>
        public string FullName { get; set; } = string.Empty;
    }
}
