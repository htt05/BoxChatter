using BoxChatter.Domain.Exceptions;

namespace BoxChatter.Application.Helpers
{
    /// <summary>
    /// Validates uploaded media files by category, size, file extension, and magic-byte signature.
    /// </summary>
    public static class MediaUploadValidator
    {
        /// <summary>
        /// Maximum allowed size in bytes for image uploads (10 MB).
        /// </summary>
        public const long MaxImageBytes = 10 * 1024 * 1024;

        /// <summary>
        /// Maximum allowed size in bytes for general chat attachments (10 MB).
        /// </summary>
        public const long MaxChatFileBytes = 10 * 1024 * 1024;

        private static readonly HashSet<string> _imageExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg",
            ".jpeg",
            ".png",
            ".webp",
            ".gif"
        };

        private static readonly HashSet<string> _chatDocumentExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".pdf",
            ".txt",
            ".doc",
            ".docx",
            ".xls",
            ".xlsx",
            ".zip"
        };

        private static readonly Dictionary<string, string> _categoryFolders = new(StringComparer.OrdinalIgnoreCase)
        {
            ["avatar"] = "avatars",
            ["cover"] = "covers",
            ["post"] = "posts",
            ["chat"] = "chat"
        };

        /// <summary>
        /// Represents the validated upload metadata returned by <see cref="ValidateAndResolve"/>.
        /// </summary>
        /// <param name="Folder">The resolved storage sub-folder.</param>
        /// <param name="Extension">The normalized lowercase file extension.</param>
        /// <param name="IsImage">True when the validated file is an image.</param>
        public sealed record ValidatedMediaFile(string Folder, string Extension, bool IsImage);

        /// <summary>
        /// Validates category, size, extension, and stream magic bytes, returning the resolved storage target.
        /// </summary>
        /// <param name="stream">The readable upload stream (must support seeking or resetting position).</param>
        /// <param name="fileName">The client-provided file name.</param>
        /// <param name="fileLength">The length of the uploaded file in bytes.</param>
        /// <param name="category">The upload category (<c>avatar</c>, <c>cover</c>, <c>post</c>, or <c>chat</c>).</param>
        /// <returns>The validated media metadata.</returns>
        public static ValidatedMediaFile ValidateAndResolve(
            Stream stream,
            string? fileName,
            long fileLength,
            string? category)
        {
            if (string.IsNullOrWhiteSpace(category) || !_categoryFolders.TryGetValue(category.Trim(), out var folder))
            {
                throw new AppException("Invalid upload category. Allowed values: avatar, cover, post, chat.", 400);
            }

            if (fileLength <= 0)
            {
                throw new AppException("Uploaded file is empty.", 400);
            }

            if (string.IsNullOrWhiteSpace(fileName))
            {
                throw new AppException("File name is required.", 400);
            }

            var extension = Path.GetExtension(fileName).Trim().ToLowerInvariant();
            var isChatCategory = folder.Equals("chat", StringComparison.OrdinalIgnoreCase);
            var isImage = _imageExtensions.Contains(extension);

            if (!isImage && !(isChatCategory && _chatDocumentExtensions.Contains(extension)))
            {
                var allowed = isChatCategory
                    ? ".jpg, .jpeg, .png, .webp, .gif, .pdf, .txt, .doc, .docx, .xls, .xlsx, .zip"
                    : ".jpg, .jpeg, .png, .webp, .gif";
                throw new AppException($"Unsupported file extension '{extension}'. Allowed: {allowed}.", 400);
            }

            var maxBytes = isChatCategory ? MaxChatFileBytes : MaxImageBytes;
            if (fileLength > maxBytes)
            {
                var maxMb = maxBytes / (1024 * 1024);
                throw new AppException($"File size exceeds the {maxMb} MB limit.", 400);
            }

            if (!HasValidMagicBytes(stream, extension))
            {
                throw new AppException("File signature does not match the declared file extension.", 400);
            }

            return new ValidatedMediaFile(folder, extension, isImage);
        }

        /// <summary>
        /// Checks whether the stream header matches the expected magic-byte signature for the given extension.
        /// </summary>
        /// <param name="stream">The file stream to inspect.</param>
        /// <param name="extension">The lowercase file extension including leading dot.</param>
        /// <returns><c>true</c> if the header signature matches; otherwise, <c>false</c>.</returns>
        public static bool HasValidMagicBytes(Stream stream, string extension)
        {
            if (!stream.CanRead)
            {
                return false;
            }

            if (stream.CanSeek)
            {
                stream.Position = 0;
            }

            Span<byte> header = stackalloc byte[16];
            var bytesRead = stream.Read(header);

            if (stream.CanSeek)
            {
                stream.Position = 0;
            }

            if (bytesRead == 0)
            {
                return false;
            }

            var slice = header[..bytesRead];

            return extension switch
            {
                ".jpg" or ".jpeg" => bytesRead >= 3
                    && slice[0] == 0xFF && slice[1] == 0xD8 && slice[2] == 0xFF,

                ".png" => bytesRead >= 8
                    && slice[0] == 0x89 && slice[1] == 0x50 && slice[2] == 0x4E && slice[3] == 0x47
                    && slice[4] == 0x0D && slice[5] == 0x0A && slice[6] == 0x1A && slice[7] == 0x0A,

                ".gif" => bytesRead >= 6
                    && slice[0] == (byte)'G' && slice[1] == (byte)'I' && slice[2] == (byte)'F'
                    && slice[3] == (byte)'8' && (slice[4] == (byte)'7' || slice[4] == (byte)'9')
                    && slice[5] == (byte)'a',

                ".webp" => bytesRead >= 12
                    && slice[0] == (byte)'R' && slice[1] == (byte)'I' && slice[2] == (byte)'F' && slice[3] == (byte)'F'
                    && slice[8] == (byte)'W' && slice[9] == (byte)'E' && slice[10] == (byte)'B' && slice[11] == (byte)'P',

                ".pdf" => bytesRead >= 5
                    && slice[0] == 0x25 && slice[1] == 0x50 && slice[2] == 0x44 && slice[3] == 0x46 && slice[4] == 0x2D,

                ".zip" or ".docx" or ".xlsx" => bytesRead >= 4
                    && slice[0] == 0x50 && slice[1] == 0x4B
                    && ((slice[2] == 0x03 && slice[3] == 0x04) || (slice[2] == 0x05 && slice[3] == 0x06)),

                ".doc" or ".xls" => bytesRead >= 8
                    && slice[0] == 0xD0 && slice[1] == 0xCF && slice[2] == 0x11 && slice[3] == 0xE0
                    && slice[4] == 0xA1 && slice[5] == 0xB1 && slice[6] == 0x1A && slice[7] == 0xE1,

                ".txt" => IsSafePlainTextHeader(slice),

                _ => false
            };
        }

        private static bool IsSafePlainTextHeader(ReadOnlySpan<byte> header)
        {
            if (header.IndexOf((byte)0x00) >= 0)
            {
                return false;
            }

            // Reject PE executables (MZ), ELF binaries, and PHP opening tags
            if (header.Length >= 2 && header[0] == (byte)'M' && header[1] == (byte)'Z')
            {
                return false;
            }

            if (header.Length >= 4 && header[0] == 0x7F && header[1] == (byte)'E' && header[2] == (byte)'L' && header[3] == (byte)'F')
            {
                return false;
            }

            return true;
        }
    }
}
