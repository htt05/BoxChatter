using System.Text.Json;
using BoxChatter.API.Extensions;
using FluentAssertions;

namespace BoxChatter.Tests.Extensions
{
    /// <summary>
    /// Unit tests for <see cref="UtcDateTimeJsonConverter"/> verifying UTC ISO-8601 serialization.
    /// </summary>
    public class UtcDateTimeJsonConverterTests
    {
        private sealed class SampleDto
        {
            public DateTime CreatedAt { get; set; }
            public DateTime? UpdatedAt { get; set; }
        }

        [Fact]
        public void Serialize_UnspecifiedDateTimeFromSqlServer_ShouldAppendUtcZSuffix()
        {
            // Arrange
            var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
            options.Converters.Add(new UtcDateTimeJsonConverter());

            var dto = new SampleDto
            {
                CreatedAt = new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Unspecified),
                UpdatedAt = new DateTime(2026, 12, 1, 9, 5, 0, DateTimeKind.Unspecified)
            };

            // Act
            var json = JsonSerializer.Serialize(dto, options);

            // Assert
            json.Should().Contain("\"createdAt\":\"2026-12-01T09:00:00Z\"");
            json.Should().Contain("\"updatedAt\":\"2026-12-01T09:05:00Z\"");
        }
    }
}
