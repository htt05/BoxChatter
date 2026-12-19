using BoxChatter.Application.Helpers;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Settings;
using BoxChatter.Application.Services;
using BoxChatter.Domain.Entities;
using BoxChatter.Domain.Enums;
using BoxChatter.Domain.Exceptions;
using BoxChatter.Infrastructure.Data;
using BoxChatter.Infrastructure.Repositories;
using BoxChatter.Infrastructure.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace BoxChatter.Tests.Services
{
    /// <summary>
    /// Unit and repository-backed tests for <see cref="CallService"/> covering lifecycle, authorization, push reject tokens, and ICE credentials.
    /// </summary>
    public class CallServiceTests
    {
        private const string JwtSecret = "SuperSecret_BoxChatter_TestKey_AtLeast32Chars";
        private readonly Mock<IPresenceTracker> _presenceMock = new();
        private readonly Mock<ICallNotifier> _callNotifierMock = new();
        private readonly Mock<IChatNotifier> _chatNotifierMock = new();
        private readonly Mock<ICallTimeoutScheduler> _schedulerMock = new();
        private readonly Mock<INotificationService> _notificationServiceMock = new();
        private readonly Mock<IWebPushService> _webPushMock = new();
        private readonly Mock<ILogger<CallService>> _loggerMock = new();

        private static AppDbContext CreateInMemoryContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase($"BoxChatter_CallSvc_{Guid.NewGuid():N}")
                .Options;

            return new AppDbContext(options);
        }

        private CallService CreateService(
            AppDbContext db,
            ICallTracker? callTracker = null,
            CallSettings? callSettings = null,
            AiSettings? aiSettings = null,
            ICloudflareTurnClient? cloudflareTurnClient = null)
        {
            var settings = callSettings ?? new CallSettings
            {
                Enabled = true,
                TurnUrls = ["turn:turn.example.com:3478?transport=udp"],
                TurnSharedSecret = "turn-secret-key-1234567890",
                TurnCredentialTtlSeconds = 3600,
                RingingTimeoutSeconds = 30
            };

            return new CallService(
                new CallRepository(db),
                new ConversationRepository(db),
                new FriendshipRepository(db),
                new MessageRepository(db),
                new UserPushSubscriptionRepository(db),
                _presenceMock.Object,
                callTracker ?? new InMemoryCallTracker(),
                _callNotifierMock.Object,
                _chatNotifierMock.Object,
                _schedulerMock.Object,
                _notificationServiceMock.Object,
                new UnitOfWork(db),
                _loggerMock.Object,
                Options.Create(settings),
                Options.Create(new JwtSettings { SecretKey = JwtSecret }),
                Options.Create(aiSettings ?? new AiSettings()),
                _webPushMock.Object,
                cloudflareTurnClient);
        }

        private static async Task<(User Caller, User Callee, Conversation Conversation)> SeedDirectFriendsAsync(AppDbContext db)
        {
            var caller = new User { Id = Guid.NewGuid(), Username = "caller", Email = "c@test.com", FullName = "Caller User", PasswordHash = "x" };
            var callee = new User { Id = Guid.NewGuid(), Username = "callee", Email = "d@test.com", FullName = "Callee User", PasswordHash = "x" };
            db.Users.AddRange(caller, callee);

            var now = DateTime.UtcNow;
            db.Friendships.Add(new Friendship
            {
                Id = Guid.NewGuid(),
                RequesterId = caller.Id,
                AddresseeId = callee.Id,
                Status = FriendshipStatus.Accepted,
                CreatedAt = now,
                UpdatedAt = now
            });

            var conv = new Conversation
            {
                Id = UuidGenerator.NewUuidV7(),
                Type = ConversationType.Direct,
                CreatedAt = now,
                UpdatedAt = now,
                Participants =
                {
                    new ConversationParticipant { UserId = caller.Id, Role = ParticipantRole.Member, JoinedAt = now },
                    new ConversationParticipant { UserId = callee.Id, Role = ParticipantRole.Member, JoinedAt = now }
                }
            };
            db.Conversations.Add(conv);
            await db.SaveChangesAsync();
            return (caller, callee, conv);
        }

        [Fact]
        public void GetIceServers_WithTurnSharedSecret_ReturnsTimeLimitedHmacCredentials()
        {
            // Arrange
            using var db = CreateInMemoryContext();
            var sut = CreateService(db);
            var userId = Guid.NewGuid();

            // Act
            var response = sut.GetIceServers(userId);

            // Assert
            response.TtlSeconds.Should().Be(3600);
            response.IceServers.Should().HaveCount(2);
            var turnServer = response.IceServers.Last();
            turnServer.Username.Should().EndWith($":{userId:D}");
            turnServer.Credential.Should().NotBeNullOrWhiteSpace();
        }

        [Fact]
        public void GetIceServers_WithStaticTurnFallback_ReturnsStaticCredentials()
        {
            // Arrange
            using var db = CreateInMemoryContext();
            var sut = CreateService(db, callSettings: new CallSettings
            {
                TurnUrls = ["turn:managed.example.com:3478"],
                TurnStaticUsername = "static-user",
                TurnStaticCredential = "static-pass"
            });

            // Act
            var response = sut.GetIceServers(Guid.NewGuid());

            // Assert
            var turnServer = response.IceServers.Last();
            turnServer.Username.Should().Be("static-user");
            turnServer.Credential.Should().Be("static-pass");
        }

        [Fact]
        public async Task StartCallAsync_WhenNotAcceptedFriendsOrBlocked_ThrowsForbidden403()
        {
            // Arrange
            await using var db = CreateInMemoryContext();
            var (caller, callee, conv) = await SeedDirectFriendsAsync(db);
            var friendship = await db.Friendships.FirstAsync();
            friendship.Status = FriendshipStatus.Blocked;
            await db.SaveChangesAsync();
            _presenceMock.Setup(p => p.IsOnline(callee.Id)).Returns(true);

            var sut = CreateService(db);

            // Act
            var act = () => sut.StartCallAsync(caller.Id, conv.Id, "conn-1");

            // Assert
            await act.Should().ThrowAsync<AppException>().Where(ex => ex.StatusCode == 403);
        }

        [Fact]
        public async Task StartCallAsync_WhenCalleeOfflineAndNoPushSubscription_ThrowsConflict409()
        {
            // Arrange
            await using var db = CreateInMemoryContext();
            var (caller, callee, conv) = await SeedDirectFriendsAsync(db);
            _presenceMock.Setup(p => p.IsOnline(callee.Id)).Returns(false);

            var sut = CreateService(db);

            // Act
            var act = () => sut.StartCallAsync(caller.Id, conv.Id, "conn-1");

            // Assert
            await act.Should().ThrowAsync<AppException>()
                .Where(ex => ex.StatusCode == 409 && ex.Message.Contains("không thể nhận cuộc gọi"));
        }

        [Fact]
        public async Task StartCallAcceptAndEndLifecycle_PersistsCallMessageAndNotifiesBothUsers()
        {
            // Arrange
            await using var db = CreateInMemoryContext();
            var (caller, callee, conv) = await SeedDirectFriendsAsync(db);
            _presenceMock.Setup(p => p.IsOnline(callee.Id)).Returns(true);
            var sut = CreateService(db);

            // Act
            var started = await sut.StartCallAsync(caller.Id, conv.Id, "conn-caller");
            var accepted = await sut.AcceptCallAsync(callee.Id, started.Id, "conn-callee-1");
            var ended = await sut.EndCallAsync(caller.Id, started.Id);

            // Assert
            started.Status.Should().Be(CallStatus.Ringing);
            accepted.Status.Should().Be(CallStatus.Active);
            ended.Status.Should().Be(CallStatus.Ended);
            ended.EndReason.Should().Be(CallEndReason.NormalHangup);

            _callNotifierMock.Verify(n => n.NotifyIncomingCallAsync(callee.Id, It.IsAny<BoxChatter.Application.Models.Responses.CallSessionResponse>(), It.IsAny<CancellationToken>()), Times.Once);
            _callNotifierMock.Verify(n => n.NotifyCallAnsweredElsewhereAsync(callee.Id, started.Id, "conn-callee-1", It.IsAny<CancellationToken>()), Times.Once);
            _callNotifierMock.Verify(n => n.NotifyCallAcceptedAsync(caller.Id, It.IsAny<BoxChatter.Application.Models.Responses.CallSessionResponse>(), It.IsAny<CancellationToken>()), Times.Once);

            var callMessage = await db.Messages.FirstOrDefaultAsync(m => m.CallId == started.Id);
            callMessage.Should().NotBeNull();
            callMessage!.MessageType.Should().Be(MessageType.Call);
            callMessage.Content.Should().StartWith("Cuộc gọi thoại ");
        }

        [Fact]
        public async Task HandleRingingTimeoutAsync_MarksMissedCreatesMessageNotificationAndPush()
        {
            // Arrange
            await using var db = CreateInMemoryContext();
            var (caller, callee, conv) = await SeedDirectFriendsAsync(db);
            _presenceMock.Setup(p => p.IsOnline(callee.Id)).Returns(false);
            db.UserPushSubscriptions.Add(new UserPushSubscription
            {
                Id = Guid.NewGuid(),
                UserId = callee.Id,
                Endpoint = "https://fcm.googleapis.com/fcm/send/test",
                EndpointHash = "hash-1",
                P256dh = "p256dh",
                Auth = "auth",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            var sut = CreateService(db);
            var started = await sut.StartCallAsync(caller.Id, conv.Id, "conn-caller");

            // Act
            await sut.HandleRingingTimeoutAsync(started.Id);

            // Assert
            var call = await db.Calls.FirstAsync(c => c.Id == started.Id);
            call.Status.Should().Be(CallStatus.Missed);
            call.EndReason.Should().Be(CallEndReason.NoAnswerTimeout);

            var msg = await db.Messages.FirstOrDefaultAsync(m => m.CallId == started.Id);
            msg.Should().NotBeNull();
            msg!.Content.Should().Be("Cuộc gọi nhỡ");

            _notificationServiceMock.Verify(
                n => n.CreateAndNotifyAsync(callee.Id, caller.Id, NotificationType.MissedCall, conv.Id, started.Id, It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task RejectCallByPushTokenAsync_ValidatesTokenAndRejectsRingingCall()
        {
            // Arrange
            await using var db = CreateInMemoryContext();
            var (caller, callee, conv) = await SeedDirectFriendsAsync(db);
            _presenceMock.Setup(p => p.IsOnline(callee.Id)).Returns(true);
            var sut = CreateService(db);
            var started = await sut.StartCallAsync(caller.Id, conv.Id, "conn-caller");

            var validToken = CallPushTokenHelper.GenerateRejectToken(
                started.Id,
                callee.Id,
                DateTime.UtcNow.AddSeconds(45),
                JwtSecret);

            // Act & Assert: invalid token fails with 401
            var badAct = () => sut.RejectCallByPushTokenAsync(started.Id, "invalid.token");
            await badAct.Should().ThrowAsync<AppException>().Where(ex => ex.StatusCode == 401);

            // Act: valid token rejects call
            var rejected = await sut.RejectCallByPushTokenAsync(started.Id, validToken);

            // Assert
            rejected.Status.Should().Be(CallStatus.Rejected);
            rejected.EndReason.Should().Be(CallEndReason.CalleeRejected);
        }

        [Fact]
        public async Task GetIceServersAsync_WhenCloudflareTurnConfigured_ReturnsCloudflareServers()
        {
            // Arrange
            await using var db = CreateInMemoryContext();
            var cfMock = new Mock<ICloudflareTurnClient>();
            cfMock.SetupGet(c => c.IsConfigured).Returns(true);
            cfMock
                .Setup(c => c.GenerateIceServersAsync(It.IsAny<Guid>(), 3600, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new BoxChatter.Application.Models.Responses.IceServersResponse
                {
                    TtlSeconds = 3600,
                    IceServers =
                    [
                        new BoxChatter.Application.Models.Responses.IceServerItemResponse
                        {
                            Urls = ["turn:turn.cloudflare.com:3478?transport=udp"],
                            Username = "cf-user",
                            Credential = "cf-pass"
                        }
                    ]
                });

            var sut = CreateService(db, cloudflareTurnClient: cfMock.Object);

            // Act
            var response = await sut.GetIceServersAsync(Guid.NewGuid());

            // Assert
            response.IceServers.Should().HaveCount(1);
            response.IceServers[0].Urls.Should().Contain("turn:turn.cloudflare.com:3478?transport=udp");
            response.IceServers[0].Username.Should().Be("cf-user");
        }

        [Fact]
        public async Task GetIceServersAsync_WhenCloudflareTurnReturnsNull_FallsBackToConfiguredServers()
        {
            // Arrange
            await using var db = CreateInMemoryContext();
            var cfMock = new Mock<ICloudflareTurnClient>();
            cfMock.SetupGet(c => c.IsConfigured).Returns(true);
            cfMock
                .Setup(c => c.GenerateIceServersAsync(It.IsAny<Guid>(), 3600, It.IsAny<CancellationToken>()))
                .ReturnsAsync((BoxChatter.Application.Models.Responses.IceServersResponse?)null);

            var sut = CreateService(db, cloudflareTurnClient: cfMock.Object);

            // Act
            var response = await sut.GetIceServersAsync(Guid.NewGuid());

            // Assert
            response.IceServers.Should().HaveCount(2);
            response.IceServers.Last().Urls.Should().Contain("turn:turn.example.com:3478?transport=udp");
        }
    }
}
