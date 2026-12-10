using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace BoxChatter.Application.Helpers
{
    /// <summary>
    /// Sanitizes HTML/XML content from RSS/Atom feeds and extracts safe metadata.
    /// </summary>
    public static partial class RssContentSanitizer
    {
        private const int MaxPostContentLength = 20000;
        private const int MaxExternalIdLength = 256;
        private const int MaxExternalUrlLength = 500;

        /// <summary>
        /// Strips HTML tags, decodes HTML entities, and normalizes whitespace into clean plain text.
        /// </summary>
        /// <param name="rawHtml">The raw HTML or text string from an RSS item.</param>
        /// <returns>Sanitized plain text, or an empty string if input is blank.</returns>
        public static string StripHtmlAndNormalize(string? rawHtml)
        {
            if (string.IsNullOrWhiteSpace(rawHtml))
            {
                return string.Empty;
            }

            // Remove script/style blocks completely before stripping remaining tags
            var withoutScripts = ScriptStyleBlockRegex().Replace(rawHtml, string.Empty);
            // Replace block/break tags with newlines before stripping remaining tags
            var withBreaks = BlockBreakRegex().Replace(withoutScripts, "\n");
            var withoutTags = HtmlTagRegex().Replace(withBreaks, string.Empty);
            var decoded = WebUtility.HtmlDecode(withoutTags);
            var normalizedSpaces = MultiSpaceRegex().Replace(decoded, " ");
            var normalizedNewlines = MultiNewlineRegex().Replace(normalizedSpaces, "\n\n");

            return normalizedNewlines.Trim();
        }

        /// <summary>
        /// Builds the final BoxChatter post body combining the sanitized title and summary or full article text.
        /// </summary>
        /// <param name="title">The article title.</param>
        /// <param name="summary">The optional article summary or description.</param>
        /// <param name="fullArticleText">The optional full article body extracted from the source page.</param>
        /// <returns>Formatted plain-text post content.</returns>
        public static string BuildPostContent(string? title, string? summary, string? fullArticleText = null)
        {
            var cleanTitle = StripHtmlAndNormalize(title);
            var cleanSummary = StripHtmlAndNormalize(summary);
            var cleanFull = string.IsNullOrWhiteSpace(fullArticleText)
                ? string.Empty
                : fullArticleText.Trim();

            var body = cleanFull.Length > cleanSummary.Length ? cleanFull : cleanSummary;

            var combined = string.IsNullOrWhiteSpace(body)
                ? cleanTitle
                : string.IsNullOrWhiteSpace(cleanTitle)
                    ? body
                    : string.Equals(cleanTitle, body, StringComparison.OrdinalIgnoreCase)
                        ? cleanTitle
                        : $"{cleanTitle}\n\n{body}";

            if (combined.Length <= MaxPostContentLength)
            {
                return combined;
            }

            return string.Concat(combined.AsSpan(0, MaxPostContentLength - 3).TrimEnd(), "...");
        }

        /// <summary>
        /// Extracts readable article paragraphs from a raw HTML web page.
        /// </summary>
        /// <param name="rawPageHtml">The raw HTML document.</param>
        /// <returns>Plain-text paragraphs joined by blank lines, or <c>null</c> if nothing meaningful was found.</returns>
        public static string? ExtractReadableArticleText(string? rawPageHtml)
        {
            if (string.IsNullOrWhiteSpace(rawPageHtml))
            {
                return null;
            }

            var cleaned = NonContentBlockRegex().Replace(rawPageHtml, string.Empty);

            var articleMatch = ArticleBlockRegex().Match(cleaned);
            var scopeHtml = articleMatch.Success ? articleMatch.Value : cleaned;

            var paragraphs = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);

            foreach (Match match in ParagraphBlockRegex().Matches(scopeHtml))
            {
                var text = StripHtmlAndNormalize(match.Groups["inner"].Value);
                if (text.Length < 20)
                {
                    continue;
                }

                if (seen.Add(text))
                {
                    paragraphs.Add(text);
                }
            }

            if (paragraphs.Count == 0)
            {
                return null;
            }

            var joined = string.Join("\n\n", paragraphs);
            if (joined.Length <= MaxPostContentLength)
            {
                return joined;
            }

            return string.Concat(joined.AsSpan(0, MaxPostContentLength - 3).TrimEnd(), "...");
        }

        /// <summary>
        /// Extracts the first valid HTTP/HTTPS image URL from an HTML snippet (e.g., <c>&lt;img src="..."&gt;</c>).
        /// </summary>
        /// <param name="rawHtml">The raw HTML snippet.</param>
        /// <returns>A validated HTTP/HTTPS image URL, or <c>null</c> if none is found.</returns>
        public static string? ExtractFirstImageUrl(string? rawHtml)
        {
            if (string.IsNullOrWhiteSpace(rawHtml))
            {
                return null;
            }

            var match = ImgSrcRegex().Match(rawHtml);
            if (!match.Success)
            {
                return null;
            }

            var candidate = WebUtility.HtmlDecode(match.Groups["url"].Value).Trim();
            return NormalizeHttpUrl(candidate, MaxExternalUrlLength);
        }

        /// <summary>
        /// Validates and normalizes an external HTTP/HTTPS URL within the configured maximum length.
        /// </summary>
        /// <param name="rawUrl">The candidate URL.</param>
        /// <param name="maxLength">Maximum allowed string length.</param>
        /// <returns>The normalized URL string, or <c>null</c> if invalid.</returns>
        public static string? NormalizeHttpUrl(string? rawUrl, int maxLength = MaxExternalUrlLength)
        {
            if (string.IsNullOrWhiteSpace(rawUrl))
            {
                return null;
            }

            var trimmed = rawUrl.Trim();
            if (trimmed.Length > maxLength
                || !Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                return null;
            }

            return uri.AbsoluteUri.Length <= maxLength ? uri.AbsoluteUri : null;
        }

        /// <summary>
        /// Produces a deterministic external identifier within 256 characters, hashing overly long IDs with SHA-256.
        /// </summary>
        /// <param name="rawId">The raw RSS guid, atom id, or fallback link URL.</param>
        /// <returns>A normalized identifier safe for indexing.</returns>
        public static string NormalizeExternalId(string rawId)
        {
            var trimmed = rawId.Trim();
            if (trimmed.Length <= MaxExternalIdLength)
            {
                return trimmed;
            }

            var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(trimmed));
            return $"sha256:{Convert.ToHexString(hashBytes).ToLowerInvariant()}";
        }

        /// <summary>
        /// Clamps a parsed publication timestamp so it never exceeds <paramref name="utcNow"/>.
        /// </summary>
        /// <param name="publishedAtUtc">The parsed publication UTC timestamp.</param>
        /// <param name="utcNow">The current UTC timestamp.</param>
        /// <returns>A safe UTC timestamp not in the future.</returns>
        public static DateTime ClampPublishedAt(DateTime publishedAtUtc, DateTime utcNow)
        {
            if (publishedAtUtc == default)
            {
                return utcNow;
            }

            var utc = publishedAtUtc.Kind == DateTimeKind.Utc
                ? publishedAtUtc
                : publishedAtUtc.ToUniversalTime();

            return utc > utcNow ? utcNow : utc;
        }

        [GeneratedRegex(@"<(script|style)\b[^>]*>[\s\S]*?</\1>", RegexOptions.IgnoreCase)]
        private static partial Regex ScriptStyleBlockRegex();

        [GeneratedRegex(@"<(?:br|p|div|li|h[1-6])\b[^>]*>", RegexOptions.IgnoreCase)]
        private static partial Regex BlockBreakRegex();

        [GeneratedRegex(@"<[^>]+>")]
        private static partial Regex HtmlTagRegex();

        [GeneratedRegex(@"[^\S\n]+")]
        private static partial Regex MultiSpaceRegex();

        [GeneratedRegex(@"\n{3,}")]
        private static partial Regex MultiNewlineRegex();

        [GeneratedRegex(@"<(script|style|noscript|svg|nav|header|footer|aside|form|figcaption)\b[^>]*>[\s\S]*?</\1>", RegexOptions.IgnoreCase)]
        private static partial Regex NonContentBlockRegex();

        [GeneratedRegex(@"<article\b[^>]*>[\s\S]*?</article>", RegexOptions.IgnoreCase)]
        private static partial Regex ArticleBlockRegex();

        [GeneratedRegex(@"<(?:p|h2|h3)\b[^>]*>(?<inner>[\s\S]*?)</(?:p|h2|h3)>", RegexOptions.IgnoreCase)]
        private static partial Regex ParagraphBlockRegex();

        [GeneratedRegex(@"<img\b[^>]*?\bsrc\s*=\s*[""'](?<url>[^""']+)[""']", RegexOptions.IgnoreCase)]
        private static partial Regex ImgSrcRegex();
    }
}
