namespace TravelApp.BusinessLogic.DTOs.Trips
{
    /// <summary>Describes whether the current user can access a trip.</summary>
    public class TripAccessInfoDTO
    {
        /// <summary>Gets or sets a value indicating whether the user is a trip participant.</summary>
        public bool IsParticipant { get; set; }
        public bool IsOwner { get; set; }
        public bool IsTripAdmin { get; set; }
        public bool IsPublic { get; set; }
    }
}
