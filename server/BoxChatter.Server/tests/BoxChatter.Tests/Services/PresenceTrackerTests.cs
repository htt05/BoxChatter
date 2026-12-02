using BoxChatter.Infrastructure.Services;
using FluentAssertions;

namespace BoxChatter.Tests.Services
{
    /// <summary>
    /// Unit tests for <see cref="InMemoryPresenceTracker"/> verifying multi-tab connection tracking.
    /// </summary>
    public class PresenceTrackerTests
    {
        [Fact]
        public void MultiTabConnectionLifecycle_ShouldReturnIsFirstOnFirstTabAndIsLastOnlyWhenAllTabsClosed()
        {
            // Arrange
            var tracker = new InMemoryPresenceTracker();
            var userId = Guid.NewGuid();
            const string tab1Conn = "conn-tab-1";
            const string tab2Conn = "conn-tab-2";

            // Act
            var isFirstOnTab1 = tracker.UserConnected(userId, tab1Conn);
            var isFirstOnTab2 = tracker.UserConnected(userId, tab2Conn);
            var isOnlineAfterBothConnect = tracker.IsOnline(userId);

            var isLastAfterTab1Disconnect = tracker.UserDisconnected(userId, tab1Conn);
            var isOnlineAfterTab1Disconnect = tracker.IsOnline(userId);

            var isLastAfterTab2Disconnect = tracker.UserDisconnected(userId, tab2Conn);
            var isOnlineAfterTab2Disconnect = tracker.IsOnline(userId);

            // Assert
            isFirstOnTab1.Should().BeTrue();
            isFirstOnTab2.Should().BeFalse();
            isOnlineAfterBothConnect.Should().BeTrue();

            isLastAfterTab1Disconnect.Should().BeFalse();
            isOnlineAfterTab1Disconnect.Should().BeTrue();

            isLastAfterTab2Disconnect.Should().BeTrue();
            isOnlineAfterTab2Disconnect.Should().BeFalse();
        }

        [Fact]
        public void GetOnlineUsers_ShouldReturnOnlyUsersWithActiveConnections()
        {
            // Arrange
            var tracker = new InMemoryPresenceTracker();
            var onlineUser = Guid.NewGuid();
            var offlineUser = Guid.NewGuid();
            tracker.UserConnected(onlineUser, "conn-1");

            // Act
            var result = tracker.GetOnlineUsers([onlineUser, offlineUser, onlineUser]);

            // Assert
            result.Should().ContainSingle().Which.Should().Be(onlineUser);
        }

        [Fact]
        public void ClearUserConnections_WhenUserHasMultipleTabs_ClearsAllAndReturnsTrue()
        {
            // Arrange
            var tracker = new InMemoryPresenceTracker();
            var userId = Guid.NewGuid();
            tracker.UserConnected(userId, "conn-1");
            tracker.UserConnected(userId, "conn-2");

            // Act
            var hadConnections = tracker.ClearUserConnections(userId);
            var secondClear = tracker.ClearUserConnections(userId);

            // Assert
            hadConnections.Should().BeTrue();
            secondClear.Should().BeFalse();
            tracker.IsOnline(userId).Should().BeFalse();
        }
    }
}
