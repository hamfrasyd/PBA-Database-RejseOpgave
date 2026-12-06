namespace TravelApp.BusinessLogic.DTOs.Groups
{
    /// <summary>A trip that belongs to a travel group.</summary>
    public class GroupTripDto
    {
        /// <summary>The unique identifier of the trip.</summary>
        public int TripId { get; set; }

        /// <summary>The name of the trip.</summary>
        public string Name { get; set; } = string.Empty;
    }
}
