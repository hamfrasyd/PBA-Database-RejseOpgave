using TravelApp.BusinessLogic.Models.Groups;
namespace TravelApp.BusinessLogic.Handlers.Group
{
    /// <summary>A member of a travel group in the get group response.</summary>
    public class GetGroupMember
    {
        /// <summary>The unique identifier of the user.</summary>
        public int UserId { get; set; }
        public GroupRole Role { get; set; }

        /// <summary>The display name of the user.</summary>
        public string Name { get; set; } = string.Empty;
    }
}