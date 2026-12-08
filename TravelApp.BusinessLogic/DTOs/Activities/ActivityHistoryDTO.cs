namespace TravelApp.BusinessLogic.DTOs.Activities
{
    /// <summary>Summarizes an activity on a user's completed trips.</summary>
    public class ActivityHistoryDTO
    {
        /// <summary>Gets or sets the activity identifier.</summary>
        public int ActivityId { get; set; }

        /// <summary>Gets or sets the activity name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the activity description.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets the number of completed trips containing the activity.</summary>
        public int CompletedTripCount { get; set; }
    }
}