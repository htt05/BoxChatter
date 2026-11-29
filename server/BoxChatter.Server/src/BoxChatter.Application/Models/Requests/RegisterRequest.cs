namespace BoxChatter.Application.Models.Requests
{
    /// <summary>
    /// Request payload for registering a new user account.
    /// </summary>
    public class RegisterRequest
    {
        /// <summary>
        /// Gets or sets the desired username (3-30 characters, letters, digits, underscores).
        /// </summary>
        public string Username { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the user's email address.
        /// </summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the account password.
        /// </summary>
        public string Password { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the user's display full name.
        /// </summary>
        public string FullName { get; set; } = string.Empty;
    }
}
