using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using BoxChatter.Application.Helpers;
using BoxChatter.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace BoxChatter.Infrastructure.Services
{
    /// <summary>
    /// Fetches and safely parses RSS 2.0 / Atom feeds and article thumbnails over HTTP.
    /// </summary>
    public class RssFeedFetcher : IRssFeedFetcher
    {
        private const int MaxFeedXmlBytes = 5 * 1024 * 1024;
        private const int MaxArticleHtmlBytes = 2 * 1024 * 1024;
        private const long MaxThumbnailBytes = MediaUploadValidator.MaxImageBytes;
        private static readonly XNamespace MediaNamespace = "http://search.yahoo.com/mrss/";
        private static readonly XNamespace ContentNamespace = "http://purl.org/rss/1.0/modules/content/";
        private static readonly XNamespace AtomNamespace = "http://www.w3.org/2005/Atom";

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<RssFeedFetcher> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="RssFeedFetcher"/> class.
        /// </summary>
        public RssFeedFetcher(
            IHttpClientFactory httpClientFactory,
            ILogger<RssFeedFetcher> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<RssParsedItem>> FetchFeedAsync(
            string feedUrl,
            int maxItems,
            CancellationToken cancellationToken = default)
        {
            if (!TryCreateSafeExternalUri(feedUrl, out var feedUri))
            {
                _logger.LogWarning("Rejected unsafe or invalid RSS feed URL: {FeedUrl}", feedUrl);
                return Array.Empty<RssParsedItem>();
            }

            var client = _httpClientFactory.CreateClient("RssFeedClient");
            using var response = await client.GetAsync(feedUri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("RSS feed {FeedUrl} returned HTTP {StatusCode}.", feedUrl, (int)response.StatusCode);
                return Array.Empty<RssParsedItem>();
            }

            var xmlBytes = await ReadBoundedBytesAsync(response.Content, MaxFeedXmlBytes, cancellationToken);
            if (xmlBytes is null || xmlBytes.Length == 0)
            {
                return Array.Empty<RssParsedItem>();
            }

            return ParseFeedXml(xmlBytes, maxItems);
        }

        /// <inheritdoc />
        public async Task<DownloadedImagePayload?> DownloadThumbnailAsync(
            string imageUrl,
            CancellationToken cancellationToken = default)
        {
            if (!TryCreateSafeExternalUri(imageUrl, out var imageUri))
            {
                return null;
            }

            var client = _httpClientFactory.CreateClient("RssFeedClient");
            using var response = await client.GetAsync(imageUri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var bytes = await ReadBoundedBytesAsync(response.Content, MaxThumbnailBytes, cancellationToken);
            if (bytes is null || bytes.Length == 0)
            {
                return null;
            }

            var fileName = ResolveImageFileName(imageUri, response.Content.Headers.ContentType?.MediaType);
            return new DownloadedImagePayload(bytes, fileName);
        }

        /// <inheritdoc />
        public async Task<string?> FetchArticleContentAsync(
            string articleUrl,
            CancellationToken cancellationToken = default)
        {
            if (!TryCreateSafeExternalUri(articleUrl, out var articleUri))
            {
                return null;
            }

            try
            {
                var client = _httpClientFactory.CreateClient("RssFeedClient");
                using var response = await client.GetAsync(articleUri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    return null;
                }

                var bytes = await ReadBoundedBytesAsync(response.Content, MaxArticleHtmlBytes, cancellationToken);
                if (bytes is null || bytes.Length == 0)
                {
                    return null;
                }

                var html = Encoding.UTF8.GetString(bytes);
                return RssContentSanitizer.ExtractReadableArticleText(html);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogDebug(ex, "Failed to extract full article content from {ArticleUrl}.", articleUrl);
                return null;
            }
        }

        /// <summary>
        /// Parses RSS 2.0 or Atom XML bytes safely with DTD processing prohibited to prevent XXE attacks.
        /// </summary>
        /// <param name="xmlBytes">The raw XML payload bytes.</param>
        /// <param name="maxItems">The maximum number of items to extract.</param>
        /// <returns>A read-only list of parsed feed items.</returns>
        public static IReadOnlyList<RssParsedItem> ParseFeedXml(byte[] xmlBytes, int maxItems)
        {
            using var stream = new MemoryStream(xmlBytes, writable: false);
            var readerSettings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                IgnoreComments = true,
                IgnoreProcessingInstructions = true,
                MaxCharactersInDocument = MaxFeedXmlBytes
            };

            using var xmlReader = XmlReader.Create(stream, readerSettings);
            var document = XDocument.Load(xmlReader);
            var root = document.Root;
            if (root is null)
            {
                return Array.Empty<RssParsedItem>();
            }

            if (root.Name.LocalName.Equals("feed", StringComparison.OrdinalIgnoreCase))
            {
                return ParseAtomEntries(root, maxItems);
            }

            return ParseRssItems(root, maxItems);
        }

        private static IReadOnlyList<RssParsedItem> ParseRssItems(XElement root, int maxItems)
        {
            var channel = root.Element("channel") ?? root;
            var results = new List<RssParsedItem>();

            foreach (var item in channel.Elements("item").Take(maxItems))
            {
                var title = (string?)item.Element("title") ?? string.Empty;
                var link = (string?)item.Element("link");
                var guid = (string?)item.Element("guid");
                var description = (string?)item.Element("description");
                var contentEncoded = (string?)item.Element(ContentNamespace + "encoded");
                var pubDateRaw = (string?)item.Element("pubDate");

                var externalId = !string.IsNullOrWhiteSpace(guid) ? guid : link ?? string.Empty;
                if (string.IsNullOrWhiteSpace(externalId))
                {
                    continue;
                }

                var thumbnailUrl =
                    (string?)item.Elements(MediaNamespace + "content")
                        .FirstOrDefault(e => IsImageMediaElement(e))?.Attribute("url")
                    ?? (string?)item.Element(MediaNamespace + "thumbnail")?.Attribute("url")
                    ?? (string?)item.Elements("enclosure")
                        .FirstOrDefault(e => ((string?)e.Attribute("type"))?.StartsWith("image/", StringComparison.OrdinalIgnoreCase) == true)
                        ?.Attribute("url")
                    ?? RssContentSanitizer.ExtractFirstImageUrl(description)
                    ?? RssContentSanitizer.ExtractFirstImageUrl(contentEncoded);

                results.Add(new RssParsedItem(
                    ExternalId: externalId.Trim(),
                    Title: title.Trim(),
                    SummaryText: !string.IsNullOrWhiteSpace(description) ? description : contentEncoded,
                    LinkUrl: link,
                    ThumbnailUrl: thumbnailUrl,
                    PublishedAtUtc: ParseDateUtc(pubDateRaw)));
            }

            return results;
        }

        private static IReadOnlyList<RssParsedItem> ParseAtomEntries(XElement root, int maxItems)
        {
            var ns = root.Name.Namespace == XNamespace.None ? AtomNamespace : root.Name.Namespace;
            var results = new List<RssParsedItem>();

            foreach (var entry in root.Elements(ns + "entry").Take(maxItems))
            {
                var title = (string?)entry.Element(ns + "title") ?? string.Empty;
                var id = (string?)entry.Element(ns + "id");
                var link = entry.Elements(ns + "link")
                    .FirstOrDefault(l => (string?)l.Attribute("rel") is null or "alternate")
                    ?.Attribute("href")?.Value;
                var summary = (string?)entry.Element(ns + "summary") ?? (string?)entry.Element(ns + "content");
                var publishedRaw = (string?)entry.Element(ns + "published") ?? (string?)entry.Element(ns + "updated");

                var externalId = !string.IsNullOrWhiteSpace(id) ? id : link ?? string.Empty;
                if (string.IsNullOrWhiteSpace(externalId))
                {
                    continue;
                }

                var thumbnailUrl =
                    (string?)entry.Element(MediaNamespace + "thumbnail")?.Attribute("url")
                    ?? (string?)entry.Elements(MediaNamespace + "content")
                        .FirstOrDefault(e => IsImageMediaElement(e))?.Attribute("url")
                    ?? RssContentSanitizer.ExtractFirstImageUrl(summary);

                results.Add(new RssParsedItem(
                    ExternalId: externalId.Trim(),
                    Title: title.Trim(),
                    SummaryText: summary,
                    LinkUrl: link,
                    ThumbnailUrl: thumbnailUrl,
                    PublishedAtUtc: ParseDateUtc(publishedRaw)));
            }

            return results;
        }

        private static bool IsImageMediaElement(XElement element)
        {
            var type = (string?)element.Attribute("type");
            var medium = (string?)element.Attribute("medium");
            return (type?.StartsWith("image/", StringComparison.OrdinalIgnoreCase) == true)
                || string.Equals(medium, "image", StringComparison.OrdinalIgnoreCase)
                || (type is null && medium is null);
        }

        private static DateTime ParseDateUtc(string? rawDate)
        {
            if (string.IsNullOrWhiteSpace(rawDate))
            {
                return DateTime.UtcNow;
            }

            if (DateTimeOffset.TryParse(
                rawDate.Trim(),
                CultureInfo.InvariantCulture,
                DateTimeStyles.AllowWhiteSpaces | DateTimeStyles.AssumeUniversal,
                out var dto))
            {
                return dto.UtcDateTime;
            }

            return DateTime.UtcNow;
        }

        private static async Task<byte[]?> ReadBoundedBytesAsync(
            HttpContent content,
            long maxBytes,
            CancellationToken cancellationToken)
        {
            if (content.Headers.ContentLength > maxBytes)
            {
                return null;
            }

            await using var stream = await content.ReadAsStreamAsync(cancellationToken);
            using var buffer = new MemoryStream();
            var chunk = new byte[16 * 1024];
            var totalRead = 0;

            int bytesRead;
            while ((bytesRead = await stream.ReadAsync(chunk, cancellationToken)) > 0)
            {
                totalRead += bytesRead;
                if (totalRead > maxBytes)
                {
                    return null;
                }

                buffer.Write(chunk, 0, bytesRead);
            }

            return buffer.ToArray();
        }

        private static string ResolveImageFileName(Uri uri, string? contentType)
        {
            var ext = Path.GetExtension(uri.AbsolutePath).ToLowerInvariant();
            if (ext is ".jpg" or ".jpeg" or ".png" or ".gif" or ".webp")
            {
                return $"rss_thumb{ext}";
            }

            return contentType?.ToLowerInvariant() switch
            {
                "image/png" => "rss_thumb.png",
                "image/gif" => "rss_thumb.gif",
                "image/webp" => "rss_thumb.webp",
                _ => "rss_thumb.jpg"
            };
        }

        private static bool TryCreateSafeExternalUri(string? rawUrl, out Uri uri)
        {
            uri = null!;
            if (string.IsNullOrWhiteSpace(rawUrl)
                || !Uri.TryCreate(rawUrl.Trim(), UriKind.Absolute, out var parsed)
                || (parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps))
            {
                return false;
            }

            if (parsed.IsLoopback || parsed.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (IPAddress.TryParse(parsed.Host, out var ip))
            {
                if (IPAddress.IsLoopback(ip) || IsPrivateOrLinkLocalIp(ip))
                {
                    return false;
                }
            }

            uri = parsed;
            return true;
        }

        private static bool IsPrivateOrLinkLocalIp(IPAddress ip)
        {
            if (ip.AddressFamily == AddressFamily.InterNetworkV6)
            {
                return ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal || ip.IsIPv6UniqueLocal;
            }

            var bytes = ip.GetAddressBytes();
            return bytes[0] switch
            {
                10 => true,
                127 => true,
                169 when bytes[1] == 254 => true,
                172 when bytes[1] >= 16 && bytes[1] <= 31 => true,
                192 when bytes[1] == 168 => true,
                _ => false
            };
        }
    }
}
