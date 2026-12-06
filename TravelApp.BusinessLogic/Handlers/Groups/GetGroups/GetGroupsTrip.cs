namespace TravelApp.BusinessLogic.Handlers.Groups
{
    /// <summary>A trip that belongs to a travel group in the get groups response.</summary>
    public class GetGroupsTrip
    {
        /// <summary>The unique identifier of the trip.</summary>
        public int TripId { get; set; }

        /// <summary>The name of the trip.</summary>
        public string Name { get; set; } = string.Empty;
    }
}