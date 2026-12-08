namespace TravelApp.BusinessLogic.DTOs.Activities
{
    /// <summary>Contains a validated AI recommendation and its metadata.</summary>
    public class GeneratedActivityRecommendationDTO
    {
        /// <summary>Gets or sets the recommended activity identifier.</summary>
        public int ActivityId { get; set; }

        /// <summary>Gets or sets the personalized explanation.</summary>
        public string Reason { get; set; } = string.Empty;

        /// <summary>Gets or sets the model used for generation.</summary>
        public string ModelName { get; set; } = string.Empty;

        /// <summary>Gets or sets the version of the generation prompt.</summary>
        public string PromptVersion { get; set; } = string.Empty;
    }
}