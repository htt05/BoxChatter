namespace BoxChatter.Application.Models.Requests
{
    /// <summary>
    /// Request payload for adding new participants to a group conversation.
    /// </summary>
    public class AddParticipantsRequest
    {
        /// <summary>
        /// Gets or sets the collection of user identifiers to add to the group.
        /// </summary>
        public List<Guid> UserIds { get; set; } = new();
    }
}
