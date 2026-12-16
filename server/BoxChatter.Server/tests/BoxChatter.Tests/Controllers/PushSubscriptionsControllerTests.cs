using System.Security.Claims;
using BoxChatter.API.Controllers;
using BoxChatter.Application.Helpers;
using BoxChatter.Application.Models.Requests;
using BoxChatter.Application.Models.Responses;
using BoxChatter.Application.Models.Settings;
using BoxChatter.Application.Validators;
using BoxChatter.Domain.Entities;
using BoxChatter.Infrastructure.Data;
using BoxChatter.Infrastructure.Repositories;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Moq;

namespace BoxChatter.Tests.Controllers
{
    /// <summary>
    /// Unit and repository-backed tests for <see cref="PushSubscriptionsController"/>.
    /// </summary>
    public class PushSubscriptionsControllerTests
    {
        private static AppDbContext CreateInMemoryContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase($"BoxChatter_PushCtrl_{Guid.NewGuid():N}")
                .Options;

            return new AppDbContext(options);
        }

        private static PushSubscriptionsController CreateController(
            AppDbContext db,
            Guid currentUserId,
            WebPushSettings settings)
        {
            var monitor = Mock.Of<IOptionsMonitor<WebPushSettings>>(m => m.CurrentValue == settings);
            var controller = new PushSubscriptionsController(
                new UserPushSubscriptionRepository(db),
                monitor,
                new UpsertPushSubscriptionRequestValidator(),
                new RemovePushSubscriptionRequestValidator());

            var httpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.NameIdentifier, currentUserId.ToString())
                ], "TestAuth"))
            };
            httpContext.Request.Headers.UserAgent = "Mozilla/5.0 UnitTest";
            controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

            return controller;
        }

        [Fact]
        public void GetConfig_ReturnsDisabledWhenNotConfigured_AndPublicKeyWhenEnabled()
        {
            // Arrange
            using var db = CreateInMemoryContext();
            var userId = Guid.NewGuid();
            var disabledCtrl = CreateController(db, userId, new WebPushSettings { Enabled = false });
            var enabledCtrl = CreateController(db, userId, new WebPushSettings
            {
                Enabled = true,
                Subject = "mailto:admin@boxchatter.com",
                PublicKey = "PUBLIC_KEY_123",
                PrivateKey = "PRIVATE_KEY_123"
            });

            // Act
            var disabledRes = (disabledCtrl.GetConfig().Result as OkObjectResult)?.Value as WebPushConfigResponse;
            var enabledRes = (enabledCtrl.GetConfig().Result as OkObjectResult)?.Value as WebPushConfigResponse;

            // Assert
            disabledRes.Should().NotBeNull();
            disabledRes!.Enabled.Should().BeFalse();
            disabledRes.PublicKey.Should().BeNull();

            enabledRes.Should().NotBeNull();
            enabledRes!.Enabled.Should().BeTrue();
            enabledRes.PublicKey.Should().Be("PUBLIC_KEY_123");
        }

        [Fact]
        public async Task Subscribe_ReassignsOwnershipWhenAnotherUserLogsInOnSameBrowser_AndOldUserCannotDelete()
        {
            // Arrange
            await using var db = CreateInMemoryContext();
            var userA = new User { Id = Guid.NewGuid(), Username = "usera", Email = "a@test.com", FullName = "User A", PasswordHash = "x", IsDeleted = true };
            var userB = new User { Id = Guid.NewGuid(), Username = "userb", Email = "b@test.com", FullName = "User B", PasswordHash = "x" };
            db.Users.AddRange(userA, userB);

            const string sharedEndpoint = "https://web.push.apple.com/Q/shared-device-endpoint";
            db.UserPushSubscriptions.Add(new UserPushSubscription
            {
                Id = UuidGenerator.NewUuidV7(),
                UserId = userA.Id,
                Endpoint = sharedEndpoint,
                EndpointHash = PushPayloadHelper.ComputeEndpointHash(sharedEndpoint),
                P256dh = "old-p256dh",
                Auth = "old-auth"
            });
            await db.SaveChangesAsync();

            var ctrlB = CreateController(db, userB.Id, new WebPushSettings());
            var ctrlA = CreateController(db, userA.Id, new WebPushSettings());

            // Act: User B subscribes with the exact same browser endpoint (even though User A was soft-deleted)
            var subscribeResult = await ctrlB.Subscribe(new UpsertPushSubscriptionRequest
            {
                Endpoint = sharedEndpoint,
                P256dh = "new-p256dh",
                Auth = "new-auth"
            }, CancellationToken.None);

            // User A attempts to delete that endpoint
            var deleteByAResult = await ctrlA.UnsubscribePost(
                new RemovePushSubscriptionRequest { Endpoint = sharedEndpoint },
                CancellationToken.None);

            // Assert
            subscribeResult.Should().BeOfType<NoContentResult>();
            deleteByAResult.Should().BeOfType<NoContentResult>();

            var subs = await db.UserPushSubscriptions.IgnoreQueryFilters().ToListAsync();
            subs.Should().ContainSingle();
            subs[0].UserId.Should().Be(userB.Id);
            subs[0].P256dh.Should().Be("new-p256dh");
            subs[0].Auth.Should().Be("new-auth");

            // User B can unsubscribe their own subscription
            var deleteByBResult = await ctrlB.UnsubscribeDelete(sharedEndpoint, null, CancellationToken.None);
            deleteByBResult.Should().BeOfType<NoContentResult>();
            (await db.UserPushSubscriptions.IgnoreQueryFilters().CountAsync()).Should().Be(0);
        }

        [Fact]
        public async Task Subscribe_RejectsNonHttpsEndpoint()
        {
            // Arrange
            await using var db = CreateInMemoryContext();
            var ctrl = CreateController(db, Guid.NewGuid(), new WebPushSettings());

            // Act
            var result = await ctrl.Subscribe(new UpsertPushSubscriptionRequest
            {
                Endpoint = "http://insecure.example.com/push",
                P256dh = "p256",
                Auth = "auth"
            }, CancellationToken.None);

            // Assert
            result.Should().BeAssignableTo<ObjectResult>();
            (result as ObjectResult)!.Value.Should().BeOfType<ValidationProblemDetails>();
        }
    }
}
