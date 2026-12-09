using System.Text;
using System.Xml;
using BoxChatter.Application.Helpers;
using BoxChatter.Application.Interfaces;
using BoxChatter.Application.Models.Settings;
using BoxChatter.Application.Services;
using BoxChatter.Domain.Entities;
using BoxChatter.Infrastructure.Services;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace BoxChatter.Tests.Services
{
    public class RssFeedSyncTests
    {
        [Fact]
        public void StripHtmlAndNormalize_RemovesScriptsAndTags_AndDecodesEntities()
        {
            var raw = "<p>Xin ch&agrave;o &amp; <strong>thế giới</strong>!</p><script>alert(1)</script><br/><img src=\"https://cdn.example.com/a.jpg\" />";

            var result = RssContentSanitizer.StripHtmlAndNormalize(raw);

            result.Should().Be("Xin chào & thế giới!");
            result.Should().NotContain("<p>").And.NotContain("<img").And.NotContain("alert(1)");
        }

        [Fact]
        public void ExtractFirstImageUrl_ReturnsOnlyValidHttpOrHttps()
        {
            RssContentSanitizer.ExtractFirstImageUrl("<img src=\"https://cdn.example.com/pic.jpg\">")
                .Should().Be("https://cdn.example.com/pic.jpg");

            RssContentSanitizer.ExtractFirstImageUrl("<img src=\"javascript:alert(1)\">")
                .Should().BeNull();
        }

        [Fact]
        public void ClampPublishedAt_ClampsFutureTimestampsToUtcNow()
        {
            var now = new DateTime(2026, 12, 9, 10, 0, 0, DateTimeKind.Utc);
            var future = now.AddDays(3);
            var past = now.AddHours(-2);

            RssContentSanitizer.ClampPublishedAt(future, now).Should().Be(now);
            RssContentSanitizer.ClampPublishedAt(past, now).Should().Be(past);
        }

        [Fact]
        public void ExtractReadableArticleText_ExtractsArticleParagraphsAndStripsBoilerplate()
        {
            var html = """
                <html>
                  <head><script>console.log('ad');</script></head>
                  <body>
                    <nav><p>Trang chủ | Thời sự | Thế giới</p></nav>
                    <article class="fck_detail">
                      <p>Đoạn văn thứ nhất của bài báo có độ dài đủ để giữ lại trong nội dung.</p>
                      <p>Đoạn văn thứ hai mô tả chi tiết sự kiện công nghệ mới nhất hôm nay.</p>
                      <script>trackView();</script>
                    </article>
                    <footer><p>Bản quyền thuộc về tòa soạn báo điện tử.</p></footer>
                  </body>
                </html>
                """;

            var extracted = RssContentSanitizer.ExtractReadableArticleText(html);

            extracted.Should().NotBeNull();
            extracted.Should().Contain("Đoạn văn thứ nhất của bài báo");
            extracted.Should().Contain("Đoạn văn thứ hai mô tả chi tiết");
            extracted.Should().NotContain("trackView").And.NotContain("Bản quyền thuộc về");
        }

        [Fact]
        public void ParseFeedXml_RejectsXxeDtdPayload()
        {
            var xxeXml = """
                <?xml version="1.0" encoding="utf-8"?>
                <!DOCTYPE rss [ <!ENTITY xxe SYSTEM "file:///etc/passwd"> ]>
                <rss version="2.0"><channel><item><title>&xxe;</title></item></channel></rss>
                """;

            var act = () => RssFeedFetcher.ParseFeedXml(Encoding.UTF8.GetBytes(xxeXml), 10);

            act.Should().Throw<XmlException>();
        }

        [Fact]
        public void ParseFeedXml_ParsesRss20ItemsAndExtractsThumbnail()
        {
            var rssXml = """
                <?xml version="1.0" encoding="utf-8"?>
                <rss version="2.0" xmlns:media="http://search.yahoo.com/mrss/">
                  <channel>
                    <title>VnExpress</title>
                    <item>
                      <title>Tin công nghệ mới</title>
                      <guid>https://vnexpress.net/tin-1</guid>
                      <link>https://vnexpress.net/tin-1</link>
                      <description><![CDATA[<a href="https://vnexpress.net/tin-1"><img src="https://i1-sohoa.vnecdn.net/thumb.jpg" /></a>Tóm tắt ngắn]]></description>
                      <pubDate>Wed, 09 Dec 2026 03:00:00 GMT</pubDate>
                    </item>
                  </channel>
                </rss>
                """;

            var items = RssFeedFetcher.ParseFeedXml(Encoding.UTF8.GetBytes(rssXml), 10);

            items.Should().HaveCount(1);
            items[0].ExternalId.Should().Be("https://vnexpress.net/tin-1");
            items[0].Title.Should().Be("Tin công nghệ mới");
            items[0].ThumbnailUrl.Should().Be("https://i1-sohoa.vnecdn.net/thumb.jpg");
        }

        [Fact]
        public async Task SyncAllFeedsAsync_DeduplicatesExistingItemsAndInsertsNewPosts()
        {
            var authorId = Guid.Parse("01900000-0000-7000-8000-000000000002");
            var fetcherMock = new Mock<IRssFeedFetcher>();
            var postRepoMock = new Mock<IPostRepository>();
            var userRepoMock = new Mock<IUserRepository>();
            var storageMock = new Mock<IFileStorageService>();
            var uowMock = new Mock<IUnitOfWork>();

            userRepoMock
                .Setup(r => r.GetByIdAsync(authorId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new User { Id = authorId, Username = "boxchatter_news", FullName = "BoxChatter News" });

            fetcherMock
                .Setup(f => f.FetchFeedAsync("https://vnexpress.net/rss/so-hoa.rss", 10, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<RssParsedItem>
                {
                    new("guid-1", "Old Article", "Summary 1", "https://vnexpress.net/1", null, DateTime.UtcNow.AddHours(-2)),
                    new("guid-2", "New Article", "Summary 2", "https://vnexpress.net/2", null, DateTime.UtcNow.AddHours(-1))
                });

            postRepoMock
                .Setup(r => r.GetExistingExternalPostIdsAsync("Rss", It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new HashSet<string>(StringComparer.Ordinal) { "guid-1" });

            var settings = Options.Create(new RssSyncSettings
            {
                Enabled = true,
                DownloadThumbnails = false,
                DefaultAuthorUserId = authorId,
                Feeds = new List<RssFeedSourceOptions>
                {
                    new() { Name = "VnExpress Số hóa", FeedUrl = "https://vnexpress.net/rss/so-hoa.rss", Enabled = true }
                }
            });

            var service = new RssFeedSyncService(
                fetcherMock.Object,
                postRepoMock.Object,
                userRepoMock.Object,
                storageMock.Object,
                uowMock.Object,
                settings,
                NullLogger<RssFeedSyncService>.Instance);

            var importedCount = await service.SyncAllFeedsAsync();

            importedCount.Should().Be(1);
            postRepoMock.Verify(
                r => r.AddAsync(
                    It.Is<Post>(p => p.ExternalPostId == "guid-2" && p.ExternalSource == "Rss"),
                    It.IsAny<CancellationToken>()),
                Times.Once);
            uowMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task SyncAllFeedsAsync_WhenDownloadThumbnailsFalse_EmbedsExternalImageUrlWithoutDownloading()
        {
            var authorId = Guid.Parse("01900000-0000-7000-8000-000000000002");
            var fetcherMock = new Mock<IRssFeedFetcher>();
            var postRepoMock = new Mock<IPostRepository>();
            var userRepoMock = new Mock<IUserRepository>();
            var storageMock = new Mock<IFileStorageService>();
            var uowMock = new Mock<IUnitOfWork>();

            userRepoMock
                .Setup(r => r.GetByIdAsync(authorId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new User { Id = authorId, Username = "boxchatter_news", FullName = "BoxChatter News" });

            fetcherMock
                .Setup(f => f.FetchFeedAsync("https://vnexpress.net/rss/so-hoa.rss", 10, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<RssParsedItem>
                {
                    new("guid-img", "Tech News", "Long enough summary", "https://vnexpress.net/img", "https://cdn.example.com/thumb.jpg", DateTime.UtcNow.AddMinutes(-5))
                });

            postRepoMock
                .Setup(r => r.GetExistingExternalPostIdsAsync("Rss", It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new HashSet<string>(StringComparer.Ordinal));

            var settings = Options.Create(new RssSyncSettings
            {
                Enabled = true,
                DownloadThumbnails = false,
                FetchFullArticle = false,
                DefaultAuthorUserId = authorId,
                Feeds = new List<RssFeedSourceOptions>
                {
                    new() { Name = "VnExpress Số hóa", FeedUrl = "https://vnexpress.net/rss/so-hoa.rss", Enabled = true }
                }
            });

            var service = new RssFeedSyncService(
                fetcherMock.Object,
                postRepoMock.Object,
                userRepoMock.Object,
                storageMock.Object,
                uowMock.Object,
                settings,
                NullLogger<RssFeedSyncService>.Instance);

            var importedCount = await service.SyncAllFeedsAsync();

            importedCount.Should().Be(1);
            fetcherMock.Verify(f => f.DownloadThumbnailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
            storageMock.Verify(s => s.UploadImageAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
            postRepoMock.Verify(
                r => r.AddAsync(
                    It.Is<Post>(p => p.MediaItems.Count == 1
                        && p.MediaItems.First().Url == "https://cdn.example.com/thumb.jpg"
                        && p.MediaItems.First().PublicId == null),
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }
    }
}
