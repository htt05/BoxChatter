namespace BoxChatter.Application.Models.Requests
{
    /// <summary>
    /// Request payload for authenticating an existing user.
    /// </summary>
    public class LoginRequest
    {
        /// <summary>
        /// Gets or sets the user's email address or username.
        /// </summary>
        public string Identifier { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the account password.
        /// </summary>
        public string Password { get; set; } = string.Empty;
    }
}
