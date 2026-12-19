using BoxChatter.Application.Interfaces;
using BoxChatter.Infrastructure.Services;
using FluentAssertions;

namespace BoxChatter.Tests.Services
{
    /// <summary>
    /// Unit tests for <see cref="InMemoryCallTracker"/> covering single-call-per-user, multi-tab claiming, and rate limiting.
    /// </summary>
    public class InMemoryCallTrackerTests
    {
        [Fact]
        public void TryStartRingingSession_WhenCallerOrCalleeBusy_ReturnsExpectedBusyResult()
        {
            // Arrange
            var tracker = new InMemoryCallTracker();
            var userA = Guid.NewGuid();
            var userB = Guid.NewGuid();
            var userC = Guid.NewGuid();
            var firstCallId = Guid.NewGuid();

            // Act
            var first = tracker.TryStartRingingSession(firstCallId, Guid.NewGuid(), userA, userB, "conn-a", DateTime.UtcNow);
            var callerBusy = tracker.TryStartRingingSession(Guid.NewGuid(), Guid.NewGuid(), userA, userC, "conn-a", DateTime.UtcNow);
            var calleeBusy = tracker.TryStartRingingSession(Guid.NewGuid(), Guid.NewGuid(), userC, userB, "conn-c", DateTime.UtcNow);

            // Assert
            first.Should().Be(CallReservationResult.Reserved);
            callerBusy.Should().Be(CallReservationResult.CallerBusy);
            calleeBusy.Should().Be(CallReservationResult.CalleeBusy);
        }

        [Fact]
        public void TryAcceptSession_WhenMultipleTabsAnswerSimultaneously_OnlyFirstTabWins()
        {
            // Arrange
            var tracker = new InMemoryCallTracker();
            var callId = Guid.NewGuid();
            var caller = Guid.NewGuid();
            var callee = Guid.NewGuid();
            tracker.TryStartRingingSession(callId, Guid.NewGuid(), caller, callee, "conn-caller", DateTime.UtcNow);

            // Act
            var tab1Accepted = tracker.TryAcceptSession(callId, callee, "conn-tab-1", out var tab1Snapshot);
            var tab2Accepted = tracker.TryAcceptSession(callId, callee, "conn-tab-2", out var tab2Snapshot);

            // Assert
            tab1Accepted.Should().BeTrue();
            tab1Snapshot.Should().NotBeNull();
            tab1Snapshot!.CalleeConnectionId.Should().Be("conn-tab-1");
            tab2Accepted.Should().BeFalse();
            tab2Snapshot.Should().BeNull();
        }

        [Fact]
        public void TryConsumeStartCallPermit_WhenExceedingLimit_RejectsAdditionalCalls()
        {
            // Arrange
            var tracker = new InMemoryCallTracker();
            var userId = Guid.NewGuid();

            // Act & Assert
            tracker.TryConsumeStartCallPermit(userId, 2).Should().BeTrue();
            tracker.TryConsumeStartCallPermit(userId, 2).Should().BeTrue();
            tracker.TryConsumeStartCallPermit(userId, 2).Should().BeFalse();
        }
    }
}
