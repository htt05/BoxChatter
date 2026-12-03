using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Settings;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace BoxChatter.Infrastructure.Services
{
    /// <summary>
    /// Enforces per-minute and per-day AI request quotas per user using <see cref="IMemoryCache"/>.
    /// </summary>
    public sealed class AiRateLimitService : IAiRateLimitService
    {
        private readonly IMemoryCache _cache;
        private readonly AiSettings _settings;
        private readonly object _syncLock = new();

        /// <summary>
        /// Initializes a new instance of the <see cref="AiRateLimitService"/> class.
        /// </summary>
        /// <param name="cache">The in-memory cache instance.</param>
        /// <param name="settings">The AI configuration settings.</param>
        public AiRateLimitService(IMemoryCache cache, IOptions<AiSettings> settings)
        {
            _cache = cache;
            _settings = settings.Value;
        }

        /// <inheritdoc />
        public bool TryConsumeQuota(Guid userId)
        {
            var now = DateTime.UtcNow;
            var minuteKey = $"ai:rl:min:{userId:N}:{now:yyyyMMddHHmm}";
            var dayKey = $"ai:rl:day:{userId:N}:{now:yyyyMMdd}";

            lock (_syncLock)
            {
                var minuteCount = _cache.Get<int?>(minuteKey) ?? 0;
                if (minuteCount >= _settings.RequestsPerMinute)
                {
                    return false;
                }

                var dayCount = _cache.Get<int?>(dayKey) ?? 0;
                if (dayCount >= _settings.RequestsPerDay)
                {
                    return false;
                }

                _cache.Set(minuteKey, minuteCount + 1, TimeSpan.FromMinutes(2));

                var tomorrowUtc = now.Date.AddDays(1);
                var remainingDay = tomorrowUtc - now;
                _cache.Set(dayKey, dayCount + 1, remainingDay > TimeSpan.Zero ? remainingDay : TimeSpan.FromHours(1));

                return true;
            }
        }
    }
}
