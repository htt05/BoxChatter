using BoxChatter.Application.Models.Settings;
using BoxChatter.Infrastructure.Services;
using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace BoxChatter.Tests.Services
{
    /// <summary>
    /// Unit tests for <see cref="AiRateLimitService"/> verifying per-minute and per-day AI quota enforcement.
    /// </summary>
    public class AiRateLimitServiceTests
    {
        [Fact]
        public void TryConsumeQuota_ExceedingPerMinuteLimit_ShouldReturnFalseOnEleventhRequest()
        {
            // Arrange
            using var cache = new MemoryCache(new MemoryCacheOptions());
            var settings = Options.Create(new AiSettings
            {
                RequestsPerMinute = 10,
                RequestsPerDay = 100
            });
            var sut = new AiRateLimitService(cache, settings);
            var userId = Guid.NewGuid();

            // Act & Assert
            for (var i = 0; i < 10; i++)
            {
                sut.TryConsumeQuota(userId).Should().BeTrue();
            }

            sut.TryConsumeQuota(userId).Should().BeFalse();
        }

        [Fact]
        public void TryConsumeQuota_ExceedingDailyLimit_ShouldReturnFalse()
        {
            // Arrange
            using var cache = new MemoryCache(new MemoryCacheOptions());
            var settings = Options.Create(new AiSettings
            {
                RequestsPerMinute = 10,
                RequestsPerDay = 3
            });
            var sut = new AiRateLimitService(cache, settings);
            var userId = Guid.NewGuid();

            // Act & Assert
            sut.TryConsumeQuota(userId).Should().BeTrue();
            sut.TryConsumeQuota(userId).Should().BeTrue();
            sut.TryConsumeQuota(userId).Should().BeTrue();
            sut.TryConsumeQuota(userId).Should().BeFalse();
        }
    }
}
