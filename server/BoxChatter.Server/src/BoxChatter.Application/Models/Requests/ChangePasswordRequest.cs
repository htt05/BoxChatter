namespace BoxChatter.Application.Models.Requests
{
    /// <summary>
    /// Request payload for changing the authenticated user's password.
    /// </summary>
    public class ChangePasswordRequest
    {
        /// <summary>
        /// Gets or sets the user's current password for verification.
        /// </summary>
        public string CurrentPassword { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the new password.
        /// </summary>
        public string NewPassword { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the confirmation of the new password.
        /// </summary>
        public string ConfirmNewPassword { get; set; } = string.Empty;
    }
}
