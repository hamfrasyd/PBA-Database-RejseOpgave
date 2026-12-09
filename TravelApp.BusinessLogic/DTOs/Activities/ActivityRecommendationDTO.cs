namespace TravelApp.BusinessLogic.DTOs.Activities
{
    /// <summary>Contains a saved activity recommendation.</summary>
    public class ActivityRecommendationDTO
    {
        /// <summary>Gets or sets the recommendation identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the city identifier.</summary>
        public int CityId { get; set; }

        /// <summary>Gets or sets the city name.</summary>
        public string CityName { get; set; } = string.Empty;

        /// <summary>Gets or sets the activity identifier.</summary>
        public int ActivityId { get; set; }

        /// <summary>Gets or sets the activity name.</summary>
        public string ActivityName { get; set; } = string.Empty;

        /// <summary>Gets or sets the personalized explanation.</summary>
        public string Reason { get; set; } = string.Empty;

        /// <summary>Gets or sets the user's age at generation.</summary>
        public int AgeAtGeneration { get; set; }

        /// <summary>Gets or sets the generation time in UTC.</summary>
        public DateTime CreatedAtUtc { get; set; }

        /// <summary>Gets or sets the model used for generation.</summary>
        public string ModelName { get; set; } = string.Empty;

        /// <summary>Gets or sets the prompt version used.</summary>
        public string PromptVersion { get; set; } = string.Empty;
    }
}