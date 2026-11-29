using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using BoxChatter.Application.Helpers;
using BoxChatter.Application.Models.Settings;
using BoxChatter.Domain.Entities;
using BoxChatter.Infrastructure.Security;
using FluentAssertions;
using Microsoft.Extensions.Options;

namespace BoxChatter.Tests.Security
{
    /// <summary>
    /// Unit tests for security helpers including <see cref="JwtTokenService"/>,
    /// <see cref="BCryptPasswordHasher"/>, and <see cref="UuidGenerator"/>.
    /// </summary>
    public class SecurityHelpersTests
    {
        [Fact]
        public void JwtTokenService_GenerateAccessToken_IncludesExpectedStandardClaims()
        {
            // Arrange
            var settings = Options.Create(new JwtSettings
            {
                SecretKey = "Test_SuperSecretKey_AtLeast32Characters!",
                Issuer = "BoxChatter.API",
                Audience = "BoxChatter.Client",
                AccessTokenExpirationMinutes = 15,
                RefreshTokenExpirationDays = 7
            });
            var sut = new JwtTokenService(settings);
            var user = new User
            {
                Id = Guid.NewGuid(),
                Username = "alice",
                Email = "alice@example.com"
            };

            // Act
            var (token, expiresAt) = sut.GenerateAccessToken(user);
            var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

            // Assert
            token.Should().NotBeNullOrWhiteSpace();
            expiresAt.Should().BeAfter(DateTime.UtcNow.AddMinutes(14));
            jwt.Issuer.Should().Be("BoxChatter.API");
            jwt.Audiences.Should().Contain("BoxChatter.Client");
            jwt.Claims.Should().Contain(c => c.Type == JwtRegisteredClaimNames.Sub && c.Value == user.Id.ToString());
            jwt.Claims.Should().Contain(c => c.Type == JwtRegisteredClaimNames.UniqueName && c.Value == "alice");
            jwt.Claims.Should().Contain(c => c.Type == JwtRegisteredClaimNames.Email && c.Value == "alice@example.com");
            jwt.Claims.Should().Contain(c => c.Type == JwtRegisteredClaimNames.Jti && !string.IsNullOrWhiteSpace(c.Value));
        }

        [Fact]
        public void JwtTokenService_GenerateRefreshTokenAndHashToken_ProducesDeterministicSha256Hex()
        {
            // Arrange
            var sut = new JwtTokenService(Options.Create(new JwtSettings()));

            // Act
            var raw1 = sut.GenerateRefreshToken();
            var raw2 = sut.GenerateRefreshToken();
            var hash1 = sut.HashToken(raw1);
            var hash1Repeat = sut.HashToken(raw1);

            // Assert
            raw1.Should().NotBeNullOrWhiteSpace();
            raw1.Should().NotBe(raw2);
            hash1.Should().HaveLength(64);
            hash1.Should().Be(hash1Repeat);
            hash1.Should().MatchRegex("^[0-9a-f]{64}$");
        }

        [Fact]
        public void BCryptPasswordHasher_HashAndVerify_VerifiesMatchingPasswordOnly()
        {
            // Arrange
            var sut = new BCryptPasswordHasher();

            // Act
            var hash = sut.Hash("Password123!");

            // Assert
            hash.Should().NotBe("Password123!");
            sut.Verify("Password123!", hash).Should().BeTrue();
            sut.Verify("WrongPassword!", hash).Should().BeFalse();
        }

        [Fact]
        public void UuidGenerator_NewUuidV7_SetsVersion7AndRfcVariant()
        {
            // Arrange & Act
            var id1 = UuidGenerator.NewUuidV7();
            var id2 = UuidGenerator.NewUuidV7();
            var bytes = id1.ToByteArray(bigEndian: true);

            // Assert
            id1.Should().NotBe(Guid.Empty);
            id1.Should().NotBe(id2);
            (bytes[6] >> 4).Should().Be(7);
            (bytes[8] >> 6).Should().Be(2);
        }
    }
}
