using BoxChatter.Application.Helpers;
using BoxChatter.Domain.Exceptions;
using FluentAssertions;

namespace BoxChatter.Tests.Helpers
{
    /// <summary>
    /// Unit tests for <see cref="CursorHelper"/> composite keyset cursor encoding and decoding.
    /// </summary>
    public class CursorHelperTests
    {
        [Fact]
        public void EncodeAndDecode_ValidValues_ShouldRoundTripAccurately()
        {
            // Arrange
            var timestamp = new DateTime(2026, 12, 1, 10, 30, 45, 123, DateTimeKind.Utc);
            var id = UuidGenerator.NewUuidV7();

            // Act
            var cursor = CursorHelper.Encode(timestamp, id);
            var (decodedTime, decodedId) = CursorHelper.Decode(cursor);

            // Assert
            decodedTime.Should().Be(timestamp);
            decodedTime.Kind.Should().Be(DateTimeKind.Utc);
            decodedId.Should().Be(id);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("not-valid-base64!!!")]
        [InlineData("aW52YWxpZC1mb3JtYXQ")]
        public void Decode_MalformedCursor_ShouldThrow400AppException(string malformedCursor)
        {
            // Arrange
            var act = () => CursorHelper.Decode(malformedCursor);

            // Act & Assert
            act.Should().Throw<AppException>()
                .Which.StatusCode.Should().Be(400);
        }
    }
}
