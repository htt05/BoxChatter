using System.Net;
using System.Security.Cryptography;
using BoxChatter.Application.Helpers;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Settings;
using BoxChatter.Domain.Entities;
using BoxChatter.Infrastructure.Data;
using BoxChatter.Infrastructure.Repositories;
using BoxChatter.Infrastructure.Services;
using FluentAssertions;
using Lib.Net.Http.WebPush;
using Lib.Net.Http.WebPush.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace BoxChatter.Tests.Services
{
    /// <summary>
    /// Unit and repository-backed tests for <see cref="WebPushService"/> and <see cref="WebPushDispatcher"/>.
    /// </summary>
    public class WebPushServiceTests
    {
        private readonly Mock<IPushTransportClient> _transportMock = new();
        private readonly Mock<ILogger<WebPushDispatcher>> _loggerMock = new();

        private static AppDbContext CreateInMemoryContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase($"BoxChatter_WebPush_{Guid.NewGuid():N}")
                .Options;

            return new AppDbContext(options);
        }

        private static WebPushSettings CreateValidSettings(bool enabled = true)
        {
            using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var parameters = ecdsa.ExportParameters(includePrivateParameters: true);
            var publicBytes = new byte[65];
            publicBytes[0] = 0x04;
            Buffer.BlockCopy(parameters.Q.X!, 0, publicBytes, 1, 32);
            Buffer.BlockCopy(parameters.Q.Y!, 0, publicBytes, 33, 32);

            static string ToBase64Url(byte[] bytes) =>
                Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

            return new WebPushSettings
            {
                Enabled = enabled,
                Subject = "mailto:support@boxchatter.com",
                PublicKey = ToBase64Url(publicBytes),
                PrivateKey = ToBase64Url(parameters.D!)
            };
        }

        [Fact]
        public async Task WebPushService_WhenDisabledOrInvalidSubject_DoesNotEnqueue()
        {
            // Arrange
            var disabledSettings = CreateValidSettings(enabled: false);
            var disabledMonitor = Mock.Of<IOptionsMonitor<WebPushSettings>>(
                m => m.CurrentValue == disabledSettings);
            var disabledQueue = new WebPushService(disabledMonitor);

            var badSubjectSettings = CreateValidSettings(enabled: true);
            badSubjectSettings.Subject = "http://localhost";
            var badSubjectMonitor = Mock.Of<IOptionsMonitor<WebPushSettings>>(
                m => m.CurrentValue == badSubjectSettings);
            var badSubjectQueue = new WebPushService(badSubjectMonitor);

            var workItem = new PushDispatchWorkItem(
                [Guid.NewGuid()],
                Guid.NewGuid(),
                "Alice",
                "Xin chào");

            // Act
            disabledQueue.EnqueueMessagePush(workItem);
            badSubjectQueue.EnqueueMessagePush(workItem);

            using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

            // Assert
            Func<Task> readDisabled = async () =>
            {
                await foreach (var _ in disabledQueue.ReadAllAsync(cts.Token)) { }
            };
            await readDisabled.Should().ThrowAsync<OperationCanceledException>();

            Func<Task> readBadSubject = async () =>
            {
                await foreach (var _ in badSubjectQueue.ReadAllAsync(cts.Token)) { }
            };
            await readBadSubject.Should().ThrowAsync<OperationCanceledException>();
        }

        [Fact]
        public async Task DispatchAsync_ValidSubscription_SendsTruncatedPayloadAndTouchesLastUsedAt()
        {
            // Arrange
            await using var db = CreateInMemoryContext();
            var user = new User { Id = Guid.NewGuid(), Username = "alice", Email = "a@test.com", FullName = "Alice", PasswordHash = "x" };
            db.Users.Add(user);

            var endpoint = "https://fcm.googleapis.com/fcm/send/token-1";
            var sub = new UserPushSubscription
            {
                Id = UuidGenerator.NewUuidV7(),
                UserId = user.Id,
                Endpoint = endpoint,
                EndpointHash = PushPayloadHelper.ComputeEndpointHash(endpoint),
                P256dh = "p256dh-key",
                Auth = "auth-secret",
                CreatedAt = DateTime.UtcNow.AddDays(-1),
                UpdatedAt = DateTime.UtcNow.AddDays(-1),
                LastUsedAt = null
            };
            db.UserPushSubscriptions.Add(sub);
            await db.SaveChangesAsync();

            PushMessage? capturedMessage = null;
            _transportMock
                .Setup(t => t.SendAsync(
                    It.IsAny<PushSubscription>(),
                    It.IsAny<PushMessage>(),
                    It.IsAny<VapidAuthentication>(),
                    It.IsAny<CancellationToken>()))
                .Callback<PushSubscription, PushMessage, VapidAuthentication, CancellationToken>((_, msg, _, _) =>
                {
                    capturedMessage = msg;
                })
                .Returns(Task.CompletedTask);

            var sut = new WebPushDispatcher(
                new UserPushSubscriptionRepository(db),
                _transportMock.Object,
                Options.Create(CreateValidSettings()),
                _loggerMock.Object);

            var longBody = new string('A', 600);
            var convId = UuidGenerator.NewUuidV7();

            // Act
            await sut.DispatchAsync(new PushDispatchWorkItem(
                [user.Id],
                convId,
                "Minh Anh",
                longBody,
                "/uploads/relative-avatar.png"));

            // Assert
            capturedMessage.Should().NotBeNull();
            capturedMessage!.TimeToLive.Should().Be(86_400);
            capturedMessage.Content.Should().Contain("/web-app-manifest-192x192.png");
            capturedMessage.Content.Length.Should().BeLessThan(500);

            var refreshedSub = await db.UserPushSubscriptions.FirstAsync(s => s.Id == sub.Id);
            refreshedSub.LastUsedAt.Should().NotBeNull();
        }

        [Fact]
        public async Task DispatchAsync_404And410_RemovesExpiredSubscriptions_And500DoesNotThrow()
        {
            // Arrange
            await using var db = CreateInMemoryContext();
            var user = new User { Id = Guid.NewGuid(), Username = "bob", Email = "b@test.com", FullName = "Bob", PasswordHash = "x" };
            db.Users.Add(user);

            var ep404 = "https://fcm.googleapis.com/fcm/send/expired-404";
            var ep410 = "https://web.push.apple.com/Q/expired-410";
            var ep500 = "https://updates.push.services.mozilla.com/wpush/v2/transient-500";

            db.UserPushSubscriptions.AddRange(
                new UserPushSubscription
                {
                    Id = UuidGenerator.NewUuidV7(),
                    UserId = user.Id,
                    Endpoint = ep404,
                    EndpointHash = PushPayloadHelper.ComputeEndpointHash(ep404),
                    P256dh = "k1",
                    Auth = "a1"
                },
                new UserPushSubscription
                {
                    Id = UuidGenerator.NewUuidV7(),
                    UserId = user.Id,
                    Endpoint = ep410,
                    EndpointHash = PushPayloadHelper.ComputeEndpointHash(ep410),
                    P256dh = "k2",
                    Auth = "a2"
                },
                new UserPushSubscription
                {
                    Id = UuidGenerator.NewUuidV7(),
                    UserId = user.Id,
                    Endpoint = ep500,
                    EndpointHash = PushPayloadHelper.ComputeEndpointHash(ep500),
                    P256dh = "k3",
                    Auth = "a3"
                });
            await db.SaveChangesAsync();

            _transportMock
                .Setup(t => t.SendAsync(
                    It.Is<PushSubscription>(s => s.Endpoint == ep404),
                    It.IsAny<PushMessage>(),
                    It.IsAny<VapidAuthentication>(),
                    It.IsAny<CancellationToken>()))
                .ThrowsAsync(new PushServiceClientException("Not Found", HttpStatusCode.NotFound));

            _transportMock
                .Setup(t => t.SendAsync(
                    It.Is<PushSubscription>(s => s.Endpoint == ep410),
                    It.IsAny<PushMessage>(),
                    It.IsAny<VapidAuthentication>(),
                    It.IsAny<CancellationToken>()))
                .ThrowsAsync(new PushServiceClientException("Gone", HttpStatusCode.Gone));

            _transportMock
                .Setup(t => t.SendAsync(
                    It.Is<PushSubscription>(s => s.Endpoint == ep500),
                    It.IsAny<PushMessage>(),
                    It.IsAny<VapidAuthentication>(),
                    It.IsAny<CancellationToken>()))
                .ThrowsAsync(new PushServiceClientException("Server Error", HttpStatusCode.InternalServerError));

            var sut = new WebPushDispatcher(
                new UserPushSubscriptionRepository(db),
                _transportMock.Object,
                Options.Create(CreateValidSettings()),
                _loggerMock.Object);

            // Act
            var act = () => sut.DispatchAsync(new PushDispatchWorkItem(
                [user.Id],
                UuidGenerator.NewUuidV7(),
                "Alice",
                "Hello!"));

            // Assert
            await act.Should().NotThrowAsync();

            var remaining = await db.UserPushSubscriptions.ToListAsync();
            remaining.Should().ContainSingle();
            remaining[0].Endpoint.Should().Be(ep500);
            remaining[0].LastUsedAt.Should().BeNull();
        }
    }
}
