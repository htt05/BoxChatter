namespace BoxChatter.Application.Models.Requests
{
    /// <summary>
    /// Request body for rejecting an incoming call directly from a Web Push notification action.
    /// </summary>
    public class RejectCallPushRequest
    {
        /// <summary>
        /// Gets or sets the short-lived HMAC token authorizing the callee to reject the call.
        /// </summary>
        public string Token { get; set; } = string.Empty;
    }
}
