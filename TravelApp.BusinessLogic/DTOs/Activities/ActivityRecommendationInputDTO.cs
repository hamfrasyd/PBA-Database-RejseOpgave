namespace TravelApp.BusinessLogic.DTOs.Activities
{
    /// <summary>Contains the data used to generate a recommendation.</summary>
    public class ActivityRecommendationInputDTO
    {
        /// <summary>Gets or sets the user's current age.</summary>
        public int Age { get; set; }

        /// <summary>Gets or sets the requested city's identifier.</summary>
        public int CityId { get; set; }

        /// <summary>Gets or sets the requested city's name.</summary>
        public string CityName { get; set; } = string.Empty;

        /// <summary>Gets or sets the activities the model may choose from.</summary>
        public List<ActivityDTO> Candidates { get; set; } = [];

        /// <summary>Gets or sets aggregated activities from completed trips.</summary>
        public List<ActivityHistoryDTO> History { get; set; } = [];
    }
}