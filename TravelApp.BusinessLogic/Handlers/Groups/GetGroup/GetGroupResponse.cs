namespace TravelApp.BusinessLogic.Handlers.Group
{
    /// <summary>The response for get group.</summary>
    public class GetGroupResponse
    {
        /// <summary>The unique identifier of the travel group.</summary>
        public int Id { get; set; }

        /// <summary>The name of the travel group.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>An optional description of the travel group.</summary>
        public string? Description { get; set; }
        public bool IsPrivate { get; set; }

        /// <summary>The users who are members of the group.</summary>
        public List<GetGroupMember> Members { get; set; } = new();

        /// <summary>The trips that belong to the group.</summary>
        public List<GetGroupTrip> Trips { get; set; } = new();
    }
}