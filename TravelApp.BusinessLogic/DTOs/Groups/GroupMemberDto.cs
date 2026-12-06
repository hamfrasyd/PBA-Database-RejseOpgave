using TravelApp.BusinessLogic.Models.Groups;

namespace TravelApp.BusinessLogic.DTOs.Groups
{
    /// <summary>A member of a travel group.</summary>
    public class GroupMemberDto
    {
        /// <summary>The unique identifier of the user.</summary>
        public int UserId { get; set; }
        public GroupRole Role { get; set; }

        /// <summary>The display name of the user.</summary>
        public string Name { get; set; } = string.Empty;
    }
}
