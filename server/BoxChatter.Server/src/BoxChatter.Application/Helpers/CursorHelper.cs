using System.Text;
using BoxChatter.Domain.Exceptions;

namespace BoxChatter.Application.Helpers
{
    /// <summary>
    /// Encodes and decodes composite keyset pagination cursors of the form <c>{createdAtUtcTicks}_{id}</c> using Base64Url.
    /// </summary>
    public static class CursorHelper
    {
        /// <summary>
        /// Encodes a UTC timestamp and entity identifier into a URL-safe Base64Url cursor string.
        /// </summary>
        /// <param name="createdAtUtc">The UTC creation timestamp of the boundary item.</param>
        /// <param name="id">The unique identifier of the boundary item.</param>
        /// <returns>A Base64Url-encoded cursor string.</returns>
        public static string Encode(DateTime createdAtUtc, Guid id)
        {
            var utcTicks = createdAtUtc.Kind == DateTimeKind.Utc
                ? createdAtUtc.Ticks
                : DateTime.SpecifyKind(createdAtUtc, DateTimeKind.Utc).Ticks;

            var raw = $"{utcTicks}_{id:N}";
            var bytes = Encoding.UTF8.GetBytes(raw);
            return Convert.ToBase64String(bytes)
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');
        }

        /// <summary>
        /// Decodes a Base64Url cursor string into its UTC timestamp and entity identifier components.
        /// </summary>
        /// <param name="cursor">The cursor string provided by the client.</param>
        /// <returns>A tuple containing the UTC <see cref="DateTime"/> and <see cref="Guid"/>.</returns>
        /// <exception cref="AppException">Thrown with status code 400 if the cursor is malformed.</exception>
        public static (DateTime CreatedAtUtc, Guid Id) Decode(string cursor)
        {
            if (string.IsNullOrWhiteSpace(cursor))
            {
                throw new AppException("Invalid pagination cursor.", 400);
            }

            try
            {
                var padded = cursor.Trim()
                    .Replace('-', '+')
                    .Replace('_', '/');

                switch (padded.Length % 4)
                {
                    case 2:
                        padded += "==";
                        break;
                    case 3:
                        padded += "=";
                        break;
                    case 1:
                        throw new AppException("Invalid pagination cursor.", 400);
                }

                var bytes = Convert.FromBase64String(padded);
                var raw = Encoding.UTF8.GetString(bytes);
                var parts = raw.Split('_', 2, StringSplitOptions.RemoveEmptyEntries);

                if (parts.Length != 2
                    || !long.TryParse(parts[0], out var ticks)
                    || ticks < DateTime.MinValue.Ticks
                    || ticks > DateTime.MaxValue.Ticks
                    || !Guid.TryParse(parts[1], out var id))
                {
                    throw new AppException("Invalid pagination cursor.", 400);
                }

                return (new DateTime(ticks, DateTimeKind.Utc), id);
            }
            catch (AppException)
            {
                throw;
            }
            catch (FormatException)
            {
                throw new AppException("Invalid pagination cursor.", 400);
            }
        }
    }
}
