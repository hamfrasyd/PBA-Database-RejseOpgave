namespace TravelApp.BusinessLogic.Handlers.Group
{
    /// <summary>A trip that belongs to a travel group in the get group response.</summary>
    public class GetGroupTrip
    {
        /// <summary>The unique identifier of the trip.</summary>
        public int TripId { get; set; }

        /// <summary>The name of the trip.</summary>
        public string Name { get; set; } = string.Empty;
    }
}