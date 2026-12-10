namespace BoxChatter.Infrastructure.Repositories
{
    /// <summary>
    /// Helper for escaping MySQL <c>LIKE</c> wildcard characters in search patterns.
    /// </summary>
    public static class LikePatternHelper
    {
        /// <summary>
        /// The escape character used in MySQL <c>LIKE ... ESCAPE</c> expressions.
        /// </summary>
        public const string EscapeCharacter = "\\";

        /// <summary>
        /// Builds a case-insensitive substring <c>LIKE</c> pattern with MySQL wildcard escaping.
        /// </summary>
        /// <param name="query">The raw user search text.</param>
        /// <returns>An escaped <c>%...%</c> pattern safe for <c>EF.Functions.Like</c>.</returns>
        public static string BuildContainsPattern(string query)
        {
            var escaped = query
                .Replace("\\", "\\\\")
                .Replace("%", "\\%")
                .Replace("_", "\\_");

            return $"%{escaped}%";
        }
    }
}
