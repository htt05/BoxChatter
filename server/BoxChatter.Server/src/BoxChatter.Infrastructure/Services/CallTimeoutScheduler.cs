using System.Collections.Concurrent;
using BoxChatter.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BoxChatter.Infrastructure.Services
{
    /// <summary>
    /// Singleton timer scheduler executing server-side voice call timeouts within isolated DI scopes.
    /// </summary>
    public sealed class CallTimeoutScheduler : ICallTimeoutScheduler
    {
        private readonly ConcurrentDictionary<string, CancellationTokenSource> _timers = new();
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<CallTimeoutScheduler> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="CallTimeoutScheduler"/> class.
        /// </summary>
        public CallTimeoutScheduler(
            IServiceScopeFactory scopeFactory,
            ILogger<CallTimeoutScheduler> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        /// <inheritdoc />
        public void ScheduleRingingTimeout(Guid callId, TimeSpan delay)
        {
            var key = GetRingingKey(callId);
            Schedule(key, delay, async (callService, ct) =>
                await callService.HandleRingingTimeoutAsync(callId, ct));
        }

        /// <inheritdoc />
        public void ScheduleDisconnectGraceTimeout(Guid callId, Guid disconnectedUserId, TimeSpan delay)
        {
            var key = GetDisconnectKey(callId, disconnectedUserId);
            Schedule(key, delay, async (callService, ct) =>
                await callService.HandleDisconnectGraceTimeoutAsync(callId, disconnectedUserId, ct));
        }

        /// <inheritdoc />
        public void CancelDisconnectGraceTimeout(Guid callId, Guid userId)
        {
            CancelByKey(GetDisconnectKey(callId, userId));
        }

        /// <inheritdoc />
        public void ScheduleMaxDurationTimeout(Guid callId, TimeSpan delay)
        {
            var key = GetMaxDurationKey(callId);
            Schedule(key, delay, async (callService, ct) =>
                await callService.HandleMaxDurationTimeoutAsync(callId, ct));
        }

        /// <inheritdoc />
        public void CancelAllTimers(Guid callId)
        {
            var prefix = $"{callId:D}:";
            foreach (var key in _timers.Keys.Where(k => k.StartsWith(prefix, StringComparison.Ordinal)).ToList())
            {
                CancelByKey(key);
            }
        }

        private void Schedule(string key, TimeSpan delay, Func<ICallService, CancellationToken, Task> callback)
        {
            CancelByKey(key);

            var cts = new CancellationTokenSource();
            if (!_timers.TryAdd(key, cts))
            {
                cts.Dispose();
                return;
            }

            _ = Task.Run(async () =>
            {
                try
                {
                    await Task.Delay(delay, cts.Token);
                    using var scope = _scopeFactory.CreateScope();
                    var callService = scope.ServiceProvider.GetRequiredService<ICallService>();
                    await callback(callService, CancellationToken.None);
                }
                catch (OperationCanceledException)
                {
                    // Expected when the call is answered or ended before the timer fires.
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error executing voice call timer {TimerKey}.", key);
                }
                finally
                {
                    if (_timers.TryRemove(new KeyValuePair<string, CancellationTokenSource>(key, cts)))
                    {
                        cts.Dispose();
                    }
                }
            });
        }

        private void CancelByKey(string key)
        {
            if (_timers.TryRemove(key, out var cts))
            {
                try
                {
                    cts.Cancel();
                }
                catch (ObjectDisposedException)
                {
                    // Already disposed concurrently.
                }
                finally
                {
                    cts.Dispose();
                }
            }
        }

        private static string GetRingingKey(Guid callId) => $"{callId:D}:ringing";
        private static string GetMaxDurationKey(Guid callId) => $"{callId:D}:max";
        private static string GetDisconnectKey(Guid callId, Guid userId) => $"{callId:D}:disc:{userId:D}";
    }
}
