using TravelApp.BusinessLogic.Models.Groups;
namespace TravelApp.BusinessLogic.Handlers.Groups
{
    /// <summary>A member of a travel group in the get groups response.</summary>
    public class GetGroupsMember
    {
        /// <summary>The unique identifier of the user.</summary>
        public int UserId { get; set; }
        public GroupRole Role { get; set; }

        /// <summary>The display name of the user.</summary>
        public string Name { get; set; } = string.Empty;
    }
}