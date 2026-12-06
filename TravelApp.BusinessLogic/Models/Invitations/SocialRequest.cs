namespace TravelApp.BusinessLogic.Models.Invitations
{
    /// <summary>A pending friendship or group membership request, separate from the established relationship.</summary>
    public class SocialRequest
    {
        public int Id { get; set; }
        public int SenderId { get; set; }
        public int ReceiverId { get; set; }
        public int? GroupId { get; set; }
        public InvitationStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? RespondedAt { get; set; }
    }
}
