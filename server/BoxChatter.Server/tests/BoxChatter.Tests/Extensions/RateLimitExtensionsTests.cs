using BoxChatter.API.Extensions;
using FluentAssertions;

namespace BoxChatter.Tests.Extensions
{
    public class RateLimitExtensionsTests
    {
        [Theory]
        [InlineData(RateLimitExtensions.AuthStrictPolicy, "Too many authentication attempts. Please try again in a minute.")]
        [InlineData(RateLimitExtensions.AuthRefreshPolicy, "Too many token refresh requests. Please try again in a minute.")]
        [InlineData(RateLimitExtensions.CreatePostPolicy, "You are posting too fast. Please wait a few minutes before creating another post.")]
        [InlineData(RateLimitExtensions.CreateCommentPolicy, "You are commenting too fast. Please wait a minute and try again.")]
        [InlineData(RateLimitExtensions.SendMessagePolicy, "You are sending messages too fast. Please wait a moment and try again.")]
        [InlineData(null, "Too many requests. Please try again later.")]
        [InlineData("unknown-policy", "Too many requests. Please try again later.")]
        public void GetRateLimitDetailMessage_ReturnsExpectedMessageForPolicy(string? policyName, string expectedDetail)
        {
            var actual = RateLimitExtensions.GetRateLimitDetailMessage(policyName);

            actual.Should().Be(expectedDetail);
        }
    }
}
